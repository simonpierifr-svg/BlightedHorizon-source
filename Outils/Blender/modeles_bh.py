# Modèles low poly du jeu (style Quaternius / Kenney : formes simples, facettes nettes, couleurs unies par matériau).
# Remplace les derniers objets photoréalistes : outils, armes, munitions, ressources, vêtements, soins, installations,
# meubles, véhicules. Chaque modèle est exporté seul en FBX (un objet, matériaux nommés par couleur).
# Conventions : mètres réels ; outils et armes de mêlée : manche le long de +Z, tête en haut, tranchant / face de frappe vers +X ;
# armes de tir : bouche vers -X, poignée vers -Z (comme l'Ultimate Gun Pack).
# Usage : blender -b --factory-startup -P modeles_bh.py -- <dossier de sortie> [noms...]
import bpy, bmesh, sys, os, math
from mathutils import Vector, Matrix, Euler

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else ["/tmp/modeles"]
OUT = args[0]; ONLY = set(args[1:])
os.makedirs(OUT, exist_ok=True)

# ---------- palette ----------
PAL = {
    "Wood": (0.42, 0.26, 0.14), "DarkWood": (0.26, 0.16, 0.09), "LightWood": (0.62, 0.45, 0.28), "Plank": (0.55, 0.38, 0.22),
    "Metal": (0.55, 0.57, 0.6), "DarkMetal": (0.25, 0.26, 0.28), "LightMetal": (0.75, 0.77, 0.8), "Rust": (0.5, 0.24, 0.12),
    "Black": (0.06, 0.06, 0.07), "Grey": (0.4, 0.4, 0.42), "LightGrey": (0.68, 0.68, 0.7), "White": (0.9, 0.9, 0.88),
    "Red": (0.7, 0.1, 0.08), "DarkRed": (0.4, 0.06, 0.05), "Orange": (0.9, 0.45, 0.1), "Yellow": (0.95, 0.78, 0.15),
    "Green": (0.25, 0.42, 0.2), "DarkGreen": (0.16, 0.26, 0.14), "Olive": (0.4, 0.42, 0.22), "Blue": (0.18, 0.35, 0.65),
    "DarkBlue": (0.12, 0.18, 0.35), "Cloth": (0.72, 0.64, 0.5), "Canvas": (0.5, 0.46, 0.34), "Leather": (0.4, 0.24, 0.13),
    "Fur": (0.48, 0.36, 0.24), "Bone": (0.86, 0.82, 0.7), "Stone": (0.5, 0.49, 0.46), "DarkStone": (0.32, 0.31, 0.3),
    "Rope": (0.7, 0.58, 0.38), "Glass": (0.3, 0.45, 0.5), "Fire": (1.0, 0.5, 0.1), "Brass": (0.8, 0.62, 0.25),
    "Coal": (0.1, 0.1, 0.1), "Sulfur": (0.92, 0.85, 0.2), "Ore": (0.55, 0.35, 0.25), "Copper": (0.75, 0.42, 0.2),
    "Purple": (0.4, 0.2, 0.5), "Teal": (0.15, 0.5, 0.5), "Cream": (0.85, 0.8, 0.65), "Pink": (0.8, 0.5, 0.55),
    "Rubber": (0.09, 0.09, 0.1), "Concrete": (0.62, 0.6, 0.57), "Screen": (0.08, 0.12, 0.14), "Paper": (0.88, 0.85, 0.75),
    "Khaki": (0.55, 0.5, 0.33), "Camo": (0.3, 0.35, 0.2), "Wool": (0.6, 0.18, 0.15),
}
_mats = {}
def M(name):
    if name in _mats: return _mats[name]
    m = bpy.data.materials.new(name); c = PAL[name]; m.diffuse_color = (*c, 1)
    m.use_nodes = True; b = m.node_tree.nodes.get("Principled BSDF"); b.inputs["Base Color"].default_value = (*c, 1)
    _mats[name] = m; return m

# ---------- primitives (créent un objet, le placent, lui donnent un matériau) ----------
parts = []
def _fin(o, mat, loc, rot, scale):
    o.location = loc; o.rotation_euler = Euler([math.radians(a) for a in rot]); o.scale = scale
    o.data.materials.clear(); o.data.materials.append(M(mat)); parts.append(o); return o
def box(sx, sy, sz, loc=(0, 0, 0), mat="Wood", rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1); return _fin(bpy.context.object, mat, loc, rot, (sx, sy, sz))
def cyl(r, h, loc=(0, 0, 0), mat="Wood", rot=(0, 0, 0), v=8, r2=None):
    if r2 is None: bpy.ops.mesh.primitive_cylinder_add(vertices=v, radius=r, depth=h)
    else: bpy.ops.mesh.primitive_cone_add(vertices=v, radius1=r, radius2=r2, depth=h)
    return _fin(bpy.context.object, mat, loc, rot, (1, 1, 1))
def ball(r, loc=(0, 0, 0), mat="Stone", sub=1, sc=(1, 1, 1), rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=sub, radius=r); return _fin(bpy.context.object, mat, loc, rot, sc)
def ring(R, r, loc=(0, 0, 0), mat="Rope", rot=(0, 0, 0), maj=10, mino=5):
    bpy.ops.mesh.primitive_torus_add(major_radius=R, minor_radius=r, major_segments=maj, minor_segments=mino); return _fin(bpy.context.object, mat, loc, rot, (1, 1, 1))
def rock(r, loc=(0, 0, 0), mat="Stone", sc=(1, 1, 0.75), seed=1):
    o = ball(r, loc, mat, 1, sc)
    import random; rnd = random.Random(seed)
    for v in o.data.vertices: v.co *= 0.8 + rnd.random() * 0.35
    return o
def wheel(r, w, loc, rot=(90, 0, 0), tyre="Rubber", hub="Grey"):
    cyl(r, w, loc, tyre, rot, 10); cyl(r * 0.55, w * 1.05, loc, hub, rot, 8)
def legs4(w, d, h, t=0.05, y0=0.0, mat="Wood"):
    for sx in (-1, 1):
        for sy in (-1, 1): box(t, t, h, (sx * (w / 2 - t / 2), sy * (d / 2 - t / 2), y0 + h / 2), mat)

def finish(name):
    """Fusionne les pièces en un objet, base du modèle à z = 0, puis exporte."""
    global parts
    bpy.ops.object.select_all(action='DESELECT')
    for o in parts: o.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    if len(parts) > 1: bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active; o.name = name; o.data.name = name
    # matériaux identiques fusionnés (un emplacement par couleur)
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.remove_doubles(threshold=0.0005); bpy.ops.object.mode_set(mode='OBJECT')
    used = []; remap = {}
    for i, s in enumerate(o.material_slots):
        n = s.material.name
        if n not in used: used.append(n)
        remap[i] = used.index(n)
    for p in o.data.polygons: p.material_index = remap[p.material_index]
    o.data.materials.clear()
    for n in used: o.data.materials.append(bpy.data.materials[n])
    for p in o.data.polygons: p.use_smooth = False
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + ".fbx"), use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL',
                             mesh_smooth_type='FACE', bake_anim=False, path_mode='STRIP')
    bpy.data.objects.remove(o); parts = []
    print("MODELE", name)

MODELS = {}
def model(fn): MODELS[fn.__name__] = fn; return fn

# =====================================================================================
# OUTILS ET MÊLÉE (manche +Z, tête en haut, tranchant vers +X)
# =====================================================================================
@model
def pioche():
    cyl(0.018, 0.78, (0, 0, 0.39), "Wood")
    box(0.05, 0.045, 0.06, (0, 0, 0.76), "DarkMetal")
    for s in (1, -1):
        box(0.17, 0.03, 0.03, (s * 0.1, 0, 0.765), "Metal", (0, s * -8, 0)); cyl(0.016, 0.07, (s * 0.205, 0, 0.745), "LightMetal", (0, s * 90, 0), 6, 0.002)
@model
def pioche_pierre():
    cyl(0.02, 0.72, (0, 0, 0.36), "Wood")
    rock(0.07, (0.06, 0, 0.7), "Stone", (1.8, 0.7, 0.6), 3); ring(0.03, 0.009, (0, 0, 0.68), "Rope", (0, 0, 0), 8, 4); ring(0.03, 0.009, (0, 0, 0.71), "Rope", (0, 0, 0), 8, 4)
@model
def hache_pierre():
    cyl(0.018, 0.55, (0, 0, 0.275), "Wood")
    rock(0.05, (0.05, 0, 0.5), "DarkStone", (1.6, 0.5, 1.1), 5); ring(0.026, 0.008, (0, 0, 0.47), "Rope", (0, 0, 0), 8, 4); ring(0.026, 0.008, (0, 0, 0.52), "Rope", (0, 0, 0), 8, 4)
@model
def marteau():
    cyl(0.016, 0.34, (0, 0, 0.17), "Wood"); cyl(0.02, 0.1, (0, 0, 0.05), "Rubber", v=8)
    box(0.13, 0.035, 0.035, (0, 0, 0.345), "Metal"); cyl(0.02, 0.03, (0.07, 0, 0.345), "LightMetal", (0, 90, 0), 8)
    box(0.05, 0.03, 0.02, (-0.085, 0, 0.35), "Metal", (0, -20, 0))
@model
def masse():
    cyl(0.02, 0.88, (0, 0, 0.44), "LightWood")
    box(0.22, 0.08, 0.08, (0, 0, 0.9), "DarkMetal"); box(0.02, 0.085, 0.085, (0.11, 0, 0.9), "Metal"); box(0.02, 0.085, 0.085, (-0.11, 0, 0.9), "Metal")
@model
def batte():
    cyl(0.017, 0.3, (0, 0, 0.15), "LightWood", v=10, r2=0.022); cyl(0.022, 0.54, (0, 0, 0.57), "LightWood", v=10, r2=0.036)
    cyl(0.036, 0.012, (0, 0, 0.845), "LightWood", v=10); cyl(0.024, 0.012, (0, 0, 0.006), "LightWood", v=10)
    cyl(0.0185, 0.18, (0, 0, 0.11), "Black", v=10);
    for z in (0.5, 0.6, 0.7): box(0.012, 0.012, 0.03, (0.034, 0.0, z), "LightGrey")  # clous
@model
def pied_de_biche():
    cyl(0.012, 0.52, (0, 0, 0.3), "Red", v=6)
    for i in range(4):
        a = math.radians(i * 40 + 20); box(0.024, 0.022, 0.05, (0.03 - 0.03 * math.cos(a), 0, 0.56 + 0.03 * math.sin(a)), "Red", (0, -(i * 40 + 20), 0))
    box(0.05, 0.03, 0.012, (0.02, 0, 0.04), "Metal", (0, -25, 0))
@model
def lance():
    cyl(0.018, 1.6, (0, 0, 0.8), "Wood", v=7); cyl(0.03, 0.18, (0, 0, 1.69), "LightMetal", v=4, r2=0.0)
    ring(0.02, 0.006, (0, 0, 1.59), "Rope", maj=8, mino=4); ring(0.02, 0.006, (0, 0, 1.56), "Rope", maj=8, mino=4)
@model
def lance_pierre():
    cyl(0.018, 1.62, (0, 0, 0.81), "Wood", v=7); rock(0.035, (0, 0, 1.68), "DarkStone", (0.7, 0.35, 1.9), 7)
    ring(0.02, 0.007, (0, 0, 1.6), "Rope", maj=8, mino=4)
@model
def massue_os():
    cyl(0.022, 0.45, (0, 0, 0.22), "Bone", v=8, r2=0.03); ball(0.06, (0, 0, 0.5), "Bone", 1, (1, 0.9, 1.3))
    ball(0.045, (0.04, 0, 0.62), "Bone", 1); ring(0.025, 0.008, (0, 0, 0.1), "Leather", maj=8, mino=4)
@model
def couteau_os():
    cyl(0.014, 0.11, (0, 0, 0.055), "Leather", v=6); box(0.035, 0.008, 0.15, (0.006, 0, 0.18), "Bone"); box(0.012, 0.008, 0.04, (0.012, 0, 0.27), "Bone", (0, 20, 0))
@model
def machette():
    box(0.03, 0.022, 0.12, (0, 0, 0.06), "Black"); box(0.05, 0.03, 0.012, (0, 0, 0.125), "DarkMetal")
    box(0.05, 0.005, 0.36, (0.008, 0, 0.31), "LightMetal"); box(0.04, 0.005, 0.06, (0.018, 0, 0.5), "LightMetal", (0, 25, 0))
@model
def epee():
    box(0.03, 0.025, 0.16, (0, 0, 0.08), "Leather"); ball(0.025, (0, 0, -0.01), "Brass"); box(0.16, 0.03, 0.02, (0, 0, 0.17), "Brass")
    box(0.045, 0.008, 0.62, (0, 0, 0.49), "LightMetal"); cyl(0.0225, 0.06, (0, 0, 0.83), "LightMetal", (0, 0, 0), 4, 0.0)
@model
def canne_peche():
    cyl(0.012, 1.7, (0, 0, 0.85), "DarkWood", v=6, r2=0.004); cyl(0.016, 0.35, (0, 0, 0.18), "Black", v=8)
    cyl(0.035, 0.03, (0.03, 0, 0.3), "Metal", (0, 90, 0), 10); for_ring = [ring(0.006, 0.0015, (0.012, 0, z), "Metal", (0, 90, 0), 6, 3) for z in (0.7, 1.1, 1.5)]
@model
def torche():
    cyl(0.02, 0.55, (0, 0, 0.27), "Wood", v=7); cyl(0.04, 0.12, (0, 0, 0.56), "Canvas", v=8, r2=0.03); ring(0.032, 0.008, (0, 0, 0.52), "Rope", maj=8, mino=4)
@model
def arc():
    # arc vertical (le long de Z), corde vers -X, poignée au centre
    n = 9
    for i in range(n):
        t = (i / (n - 1)) * 2 - 1; z = t * 0.6; x = 0.12 * (1 - t * t)
        box(0.03, 0.025, 0.16, (x, 0, z), "Wood", (0, -math.degrees(math.atan(-0.24 * t / 0.15)) * 0.9, 0))
    box(0.04, 0.035, 0.12, (0.12, 0, 0), "Leather"); cyl(0.003, 1.18, (0.0, 0, 0), "White", v=4)
@model
def arbalete():
    box(0.62, 0.05, 0.06, (0, 0, 0), "Wood"); box(0.12, 0.06, 0.09, (0.27, 0, -0.04), "Wood")  # crosse
    box(0.05, 0.04, 0.1, (0.1, 0, -0.07), "DarkWood", (0, 15, 0)); box(0.02, 0.62, 0.03, (-0.28, 0, 0.02), "DarkMetal")  # poignée, arc
    cyl(0.002, 0.62, (-0.18, 0, 0.035), "White", (90, 0, 0), 4); box(0.3, 0.008, 0.008, (-0.12, 0, 0.04), "Metal"); cyl(0.008, 0.03, (-0.28, 0, 0.04), "LightMetal", (0, -90, 0), 4, 0.0)
@model
def fleche():
    cyl(0.004, 0.7, (0, 0, 0.35), "LightWood", v=5); cyl(0.01, 0.05, (0, 0, 0.72), "Metal", v=4, r2=0.0)
    for a in (0, 120, 240): box(0.002, 0.025, 0.07, (0.01 * math.cos(math.radians(a)), 0.01 * math.sin(math.radians(a)), 0.05), "Red", (0, 0, a))
@model
def fleche_os():
    cyl(0.004, 0.7, (0, 0, 0.35), "LightWood", v=5); cyl(0.011, 0.06, (0, 0, 0.73), "Bone", v=4, r2=0.0)
    for a in (0, 120, 240): box(0.002, 0.025, 0.07, (0.01 * math.cos(math.radians(a)), 0.01 * math.sin(math.radians(a)), 0.05), "White", (0, 0, a))
@model
def fleche_feu():
    cyl(0.004, 0.7, (0, 0, 0.35), "LightWood", v=5); cyl(0.01, 0.05, (0, 0, 0.72), "Metal", v=4, r2=0.0); cyl(0.016, 0.06, (0, 0, 0.64), "Canvas", v=6)
    for a in (0, 120, 240): box(0.002, 0.025, 0.07, (0.01 * math.cos(math.radians(a)), 0.01 * math.sin(math.radians(a)), 0.05), "Orange", (0, 0, a))
@model
def carreau():
    cyl(0.005, 0.35, (0, 0, 0.175), "DarkWood", v=5); cyl(0.011, 0.04, (0, 0, 0.37), "DarkMetal", v=4, r2=0.0)
    for a in (0, 180): box(0.002, 0.02, 0.05, (0, 0, 0.03), "Black", (0, 0, a + 90))

# =====================================================================================
# LANCERS, EXPLOSIFS, SOINS
# =====================================================================================
@model
def molotov():
    cyl(0.04, 0.17, (0, 0, 0.085), "Glass", v=10); cyl(0.04, 0.04, (0, 0, 0.19), "Glass", v=10, r2=0.015); cyl(0.015, 0.06, (0, 0, 0.24), "Glass", v=8)
    cyl(0.022, 0.06, (0, 0, 0.28), "Cloth", v=6, r2=0.01); cyl(0.041, 0.09, (0, 0, 0.06), "Orange", v=10)
@model
def grenade():
    cyl(0.035, 0.09, (0, 0, 0.045), "Olive", v=8); cyl(0.036, 0.012, (0, 0, 0.02), "DarkMetal", v=8); cyl(0.036, 0.012, (0, 0, 0.07), "DarkMetal", v=8)
    cyl(0.012, 0.03, (0, 0, 0.105), "DarkMetal", v=6); box(0.012, 0.01, 0.07, (0.022, 0, 0.08), "Metal", (0, 10, 0)); ring(0.012, 0.002, (-0.015, 0, 0.11), "Metal", (90, 0, 0), 8, 3)
@model
def charge_artisanale():
    for x in (-0.03, 0, 0.03): cyl(0.016, 0.2, (x, 0, 0.1), "Red", (0, 0, 0), 8)
    ring(0.04, 0.006, (0, 0, 0.06), "Black", (0, 0, 0), 10, 4); ring(0.04, 0.006, (0, 0, 0.14), "Black", (0, 0, 0), 10, 4)
    box(0.06, 0.03, 0.04, (0, 0.03, 0.1), "DarkMetal"); cyl(0.002, 0.12, (0, 0.04, 0.2), "Yellow", (20, 0, 0), 4)
@model
def charge_demolition():
    box(0.22, 0.14, 0.08, (0, 0, 0.04), "Olive"); box(0.08, 0.05, 0.02, (0, 0, 0.09), "Black"); box(0.05, 0.003, 0.012, (0, -0.026, 0.09), "Red")
    for x in (-0.07, 0.07): box(0.012, 0.15, 0.085, (x, 0, 0.04), "Black")
@model
def explosifs():
    for i in range(3):
        for j in range(2): cyl(0.016, 0.2, (i * 0.034 - 0.034, j * 0.034 - 0.017, 0.1), "Red", (0, 0, 0), 8)
    ring(0.06, 0.005, (0, 0, 0.1), "Black", (0, 0, 0), 12, 3)
@model
def trousse():
    box(0.3, 0.12, 0.2, (0, 0, 0.1), "White"); box(0.1, 0.125, 0.03, (0, 0, 0.1), "Red"); box(0.03, 0.125, 0.1, (0, 0, 0.1), "Red"); box(0.12, 0.03, 0.02, (0, 0, 0.21), "Grey")
@model
def bandage():
    cyl(0.04, 0.07, (0, 0, 0.035), "White", (0, 0, 0), 10); cyl(0.012, 0.072, (0, 0, 0.035), "Cream", (0, 0, 0), 8); box(0.05, 0.065, 0.002, (0.04, 0, 0.035), "White", (0, 0, 0))
@model
def antibiotiques():
    cyl(0.025, 0.08, (0, 0, 0.04), "Orange", v=10); cyl(0.027, 0.02, (0, 0, 0.09), "White", v=10); box(0.002, 0.03, 0.04, (0.025, 0, 0.04), "White")
@model
def seringue():
    cyl(0.011, 0.1, (0, 0, 0.07), "Glass", v=8); cyl(0.004, 0.05, (0, 0, 0.0), "LightMetal", v=6); cyl(0.0015, 0.04, (0, 0, -0.04), "LightMetal", v=4)
    cyl(0.006, 0.05, (0, 0, 0.14), "White", v=6); box(0.03, 0.01, 0.004, (0, 0, 0.165), "White"); cyl(0.0105, 0.05, (0, 0, 0.06), "Red", v=8)
@model
def inhibiteur():
    cyl(0.016, 0.14, (0, 0, 0.07), "Blue", v=8); cyl(0.017, 0.03, (0, 0, 0.15), "Yellow", v=8); cyl(0.006, 0.02, (0, 0, -0.01), "LightMetal", v=6); box(0.002, 0.025, 0.05, (0.016, 0, 0.07), "White")

# =====================================================================================
# MUNITIONS ET RESSOURCES
# =====================================================================================
@model
def balles():
    box(0.1, 0.06, 0.05, (0, 0, 0.025), "Olive"); box(0.1, 0.06, 0.004, (0, 0, 0.051), "DarkGreen")
    for i in range(3): cyl(0.005, 0.02, (-0.03 + i * 0.03, 0, 0.062), "Brass", v=6)
@model
def cartouches():
    box(0.1, 0.07, 0.06, (0, 0, 0.03), "Red"); box(0.04, 0.071, 0.02, (0, 0, 0.03), "White")
    for i in range(4): cyl(0.01, 0.03, (-0.035 + i * 0.023, 0, 0.075), "Red", v=8);
@model
def cartouches_artisanales():
    for i in range(5): cyl(0.01, 0.06, ((i % 3) * 0.022 - 0.022, (i // 3) * 0.022, 0.03), "Brass", v=8);
    ring(0.04, 0.004, (0, 0.01, 0.03), "Rope", maj=10, mino=3)
@model
def munitions_fusil():
    box(0.14, 0.07, 0.07, (0, 0, 0.035), "Camo"); box(0.14, 0.07, 0.01, (0, 0, 0.075), "DarkGreen"); box(0.03, 0.02, 0.015, (0, 0, 0.087), "DarkMetal")
@model
def pierre(): rock(0.09, (0, 0, 0.06), "Stone", (1.2, 1, 0.8), 11)
@model
def minerai():
    rock(0.1, (0, 0, 0.07), "DarkStone", (1.2, 1, 0.8), 12)
    for p in ((0.06, 0.03, 0.09), (-0.05, -0.04, 0.08), (0.0, 0.07, 0.07)): rock(0.025, p, "Ore", (1, 1, 1), 13)
@model
def minerai_riche():
    rock(0.1, (0, 0, 0.07), "DarkStone", (1.2, 1, 0.8), 14)
    for p in ((0.06, 0.03, 0.09), (-0.05, -0.04, 0.08), (0.0, 0.07, 0.07), (0.03, -0.06, 0.1)): rock(0.03, p, "Copper", (1, 1, 1), 15)
@model
def soufre_brut():
    rock(0.1, (0, 0, 0.07), "Stone", (1.2, 1, 0.8), 16)
    for p in ((0.06, 0.03, 0.09), (-0.05, -0.04, 0.08), (0.0, 0.07, 0.07)): rock(0.03, p, "Sulfur", (1, 1, 1), 17)
@model
def soufre():
    for i, p in enumerate(((0, 0, 0.03), (0.05, 0.02, 0.025), (-0.04, 0.03, 0.02), (0.01, -0.05, 0.02))): rock(0.035 - i * 0.004, p, "Sulfur", (1, 1, 0.7), 20 + i)
@model
def charbon():
    for i, p in enumerate(((0, 0, 0.03), (0.05, 0.02, 0.025), (-0.04, 0.03, 0.02), (0.01, -0.05, 0.02), (-0.03, -0.03, 0.05))): rock(0.035, p, "Coal", (1, 1, 0.8), 30 + i)
@model
def poudre():
    cyl(0.06, 0.1, (0, 0, 0.05), "Canvas", v=8, r2=0.05); cyl(0.03, 0.04, (0, 0, 0.12), "Canvas", v=8, r2=0.01); ring(0.025, 0.006, (0, 0, 0.1), "Rope", maj=8, mino=3)
    box(0.04, 0.002, 0.04, (0, -0.058, 0.05), "Black")
@model
def metal():
    box(0.14, 0.09, 0.008, (0, 0, 0.01), "Metal", (4, 3, 10)); box(0.1, 0.07, 0.008, (0.02, 0.02, 0.03), "Rust", (-6, 8, 40)); box(0.08, 0.05, 0.008, (-0.03, -0.01, 0.045), "LightMetal", (10, -4, -20))
@model
def metal_raffine():
    cyl(0.07, 0.04, (0, 0, 0.02), "LightMetal", v=4, r2=0.055); cyl(0.07, 0.04, (0.0, 0, 0.06), "LightMetal", (0, 0, 90), 4, 0.055)
@model
def ferraille():
    box(0.14, 0.06, 0.01, (0, 0, 0.01), "Rust", (5, 0, 15)); cyl(0.012, 0.16, (0.02, 0.02, 0.03), "Metal", (90, 0, 60), 6); box(0.05, 0.05, 0.05, (-0.04, 0.01, 0.04), "DarkMetal", (20, 30, 10))
    ring(0.03, 0.008, (0.04, -0.04, 0.03), "Rust", (60, 0, 0), 8, 4)
@model
def pieces():
    for i, p in enumerate(((0, 0, 0.01), (0.05, 0.02, 0.015), (-0.03, 0.04, 0.01))):
        cyl(0.03 - i * 0.006, 0.012, p, "Brass" if i % 2 else "Metal", (0, 0, 0), 12)
        for k in range(8): a = k * 45; box(0.012, 0.008, 0.012, (p[0] + (0.032 - i * 0.006) * math.cos(math.radians(a)), p[1] + (0.032 - i * 0.006) * math.sin(math.radians(a)), p[2]), "Brass" if i % 2 else "Metal", (0, 0, a))
    cyl(0.008, 0.06, (0.0, -0.05, 0.02), "Metal", (90, 0, 30), 6)
@model
def engrenages():
    for i, p in enumerate(((0, 0, 0.01), (0.06, 0.0, 0.01))):
        cyl(0.035 - i * 0.01, 0.014, p, "Metal", (0, 0, 0), 12)
        for k in range(10): a = k * 36; r = 0.038 - i * 0.01; box(0.012, 0.01, 0.014, (p[0] + r * math.cos(math.radians(a)), p[1] + r * math.sin(math.radians(a)), p[2]), "Metal", (0, 0, a))
@model
def ressort():
    for i in range(7): ring(0.025, 0.004, (0, 0, 0.012 + i * 0.014), "LightMetal", (8, 0, 0), 10, 4)
@model
def fusible():
    cyl(0.012, 0.06, (0, 0, 0.03), "Glass", v=8); cyl(0.0125, 0.012, (0, 0, 0.006), "Brass", v=8); cyl(0.0125, 0.012, (0, 0, 0.054), "Brass", v=8)
@model
def circuit():
    box(0.12, 0.08, 0.004, (0, 0, 0.002), "Green")
    for p in ((-0.03, 0.01), (0.02, -0.02), (0.035, 0.02)): box(0.025, 0.02, 0.008, (p[0], p[1], 0.008), "Black")
    for i in range(4): box(0.004, 0.006, 0.01, (-0.04 + i * 0.01, -0.03, 0.009), "Brass")
@model
def batterie():
    box(0.18, 0.12, 0.13, (0, 0, 0.065), "Black"); box(0.18, 0.12, 0.02, (0, 0, 0.13), "Grey"); cyl(0.01, 0.02, (0.06, 0.03, 0.145), "Red", v=8); cyl(0.01, 0.02, (-0.06, 0.03, 0.145), "DarkMetal", v=8)
@model
def tissu():
    box(0.2, 0.15, 0.025, (0, 0, 0.0125), "Cloth"); box(0.19, 0.14, 0.025, (0.01, 0.005, 0.037), "Canvas", (0, 0, 6)); box(0.18, 0.14, 0.022, (-0.005, 0, 0.06), "Cloth", (0, 0, -4))
@model
def peau():
    box(0.3, 0.22, 0.012, (0, 0, 0.006), "Fur"); box(0.08, 0.06, 0.012, (0.17, 0.09, 0.006), "Fur", (0, 0, 30)); box(0.08, 0.06, 0.012, (0.17, -0.09, 0.006), "Fur", (0, 0, -30))
    box(0.08, 0.06, 0.012, (-0.17, 0.09, 0.006), "Fur", (0, 0, -30)); box(0.08, 0.06, 0.012, (-0.17, -0.09, 0.006), "Fur", (0, 0, 30))
@model
def os():
    for a, z in ((0, 0.015), (50, 0.035)):
        cyl(0.012, 0.18, (0, 0, z), "Bone", (0, 90, a), 6)
        for s in (1, -1): ball(0.02, (s * 0.09 * math.cos(math.radians(a)), s * 0.09 * math.sin(math.radians(a)), z), "Bone", 1)
@model
def graisse():
    cyl(0.045, 0.08, (0, 0, 0.04), "Glass", v=10); cyl(0.043, 0.06, (0, 0, 0.035), "Cream", v=10); cyl(0.047, 0.02, (0, 0, 0.09), "Metal", v=10)
@model
def carburant():
    box(0.22, 0.1, 0.28, (0, 0, 0.14), "Red"); box(0.06, 0.1, 0.04, (0.04, 0, 0.3), "Red"); cyl(0.015, 0.05, (-0.07, 0, 0.3), "Black", (0, 30, 0), 8)
@model
def corde():
    for i in range(3): ring(0.08 - i * 0.004, 0.01, (0, 0, 0.012 + i * 0.016), "Rope", (0, 0, i * 20), 12, 4)
@model
def bache():
    box(0.3, 0.2, 0.06, (0, 0, 0.03), "Blue"); ring(0.08, 0.008, (0.07, 0, 0.03), "Rope", (90, 0, 90), 10, 3); ring(0.08, 0.008, (-0.07, 0, 0.03), "Rope", (90, 0, 90), 10, 3)
@model
def tuyau():
    cyl(0.025, 0.5, (0, 0, 0.025), "Rust", (0, 90, 0), 8); cyl(0.03, 0.04, (0.23, 0, 0.025), "Metal", (0, 90, 0), 8)
@model
def lame():
    box(0.32, 0.05, 0.006, (0, 0, 0.003), "LightMetal"); box(0.06, 0.03, 0.006, (0.18, 0.01, 0.003), "LightMetal", (0, 0, 25)); box(0.06, 0.03, 0.008, (-0.17, 0, 0.004), "DarkMetal")
@model
def tole():
    for i in range(7): cyl(0.02, 0.5, (0, -0.12 + i * 0.04, 0.006), "Metal" if i % 3 else "Rust", (0, 90, 0), 6)
@model
def panneau():
    cyl(0.25, 0.012, (0, 0, 0.006), "Red", v=8); cyl(0.2, 0.014, (0, 0, 0.007), "White", v=8); cyl(0.014, 0.4, (0.25, 0, 0.012), "Metal", (0, 90, 0), 6)
@model
def kit_couture():
    box(0.16, 0.1, 0.05, (0, 0, 0.025), "Red"); box(0.16, 0.1, 0.01, (0, 0, 0.055), "DarkRed"); cyl(0.012, 0.02, (0.03, 0, 0.07), "White", v=8); cyl(0.012, 0.02, (-0.03, 0, 0.07), "Blue", v=8)
@model
def cadenas():
    box(0.06, 0.025, 0.06, (0, 0, 0.03), "Brass"); ring(0.022, 0.006, (0, 0, 0.065), "LightMetal", (90, 0, 0), 10, 4); cyl(0.005, 0.03, (0, -0.013, 0.025), "Black", (90, 0, 0), 6)
@model
def carte_bleue(): box(0.086, 0.054, 0.004, (0, 0, 0.002), "Blue"); box(0.02, 0.015, 0.002, (-0.025, 0.01, 0.0045), "Brass"); box(0.07, 0.008, 0.002, (0, -0.015, 0.0045), "White")
@model
def carte_rouge(): box(0.086, 0.054, 0.004, (0, 0, 0.002), "Red"); box(0.02, 0.015, 0.002, (-0.025, 0.01, 0.0045), "Brass"); box(0.07, 0.008, 0.002, (0, -0.015, 0.0045), "White")
@model
def carte_verte(): box(0.086, 0.054, 0.004, (0, 0, 0.002), "Green"); box(0.02, 0.015, 0.002, (-0.025, 0.01, 0.0045), "Brass"); box(0.07, 0.008, 0.002, (0, -0.015, 0.0045), "White")
@model
def bons():
    for i in range(3): box(0.12, 0.06, 0.002, (0.005 * i, 0.004 * i, 0.002 + i * 0.003), "Paper" if i < 2 else "Green", (0, 0, i * 7))
@model
def plan():
    cyl(0.025, 0.3, (0, 0, 0.025), "Blue", (0, 90, 0), 8); cyl(0.026, 0.02, (0.08, 0, 0.025), "White", (0, 90, 0), 8); cyl(0.026, 0.02, (-0.08, 0, 0.025), "White", (0, 90, 0), 8)
@model
def bois():
    for i, p in enumerate(((0, -0.05, 0.04), (0, 0.05, 0.04), (0.02, 0, 0.11))): cyl(0.045, 0.4, p, "Wood", (0, 90, i * 8), 7); cyl(0.04, 0.402, p, "LightWood", (0, 90, i * 8), 7)

# =====================================================================================
# VÊTEMENTS (icônes et objets au sol)
# =====================================================================================
def torso(mat, sleeves=True, trim=None, open_front=False, w=0.4, h=0.5, d=0.18):
    box(w, d, h, (0, 0, h / 2), mat)
    if sleeves:
        for s in (1, -1): box(0.12, d * 0.8, 0.4, (s * (w / 2 + 0.05), 0, h - 0.2), mat, (0, s * 12, 0))
    if trim: box(w * 0.4, d * 1.02, 0.06, (0, 0, h - 0.03), trim)
    if open_front: box(0.02, d * 1.02, h, (0, 0, h / 2), trim or "Black")
@model
def chemise_toile(): torso("Canvas", True, "Cloth")
@model
def doudoune():
    torso("Orange", True, "Black", True)
    for z in (0.12, 0.25, 0.38): box(0.42, 0.19, 0.012, (0, 0, z), "DarkRed")
@model
def poncho_peau(): cyl(0.4, 0.5, (0, 0, 0.25), "Fur", v=8, r2=0.12); cyl(0.1, 0.06, (0, 0, 0.52), "Leather", v=8)
@model
def plastron_bois():
    for i in range(5): box(0.08, 0.05, 0.5, (-0.16 + i * 0.08, 0, 0.25), "Plank" if i % 2 else "Wood")
    box(0.42, 0.06, 0.04, (0, 0, 0.12), "Rope"); box(0.42, 0.06, 0.04, (0, 0, 0.38), "Rope")
@model
def plastron_metal():
    box(0.4, 0.1, 0.5, (0, 0, 0.25), "Metal"); box(0.3, 0.12, 0.2, (0, 0, 0.34), "LightMetal");
    for p in ((-0.15, 0.06, 0.45), (0.15, 0.06, 0.45), (-0.15, 0.06, 0.05), (0.15, 0.06, 0.05)): cyl(0.012, 0.01, p, "DarkMetal", (90, 0, 0), 6)
@model
def veste_panneau():
    torso("Khaki", False); box(0.3, 0.02, 0.25, (0, -0.1, 0.3), "Yellow"); box(0.1, 0.022, 0.1, (0, -0.105, 0.3), "Black", (0, 45, 0))
@model
def combinaison():
    box(0.4, 0.18, 0.5, (0, 0, 0.75), "Yellow");
    for s in (1, -1): box(0.17, 0.17, 0.52, (s * 0.1, 0, 0.26), "Yellow"); box(0.12, 0.15, 0.4, (s * 0.25, 0, 0.8), "Yellow", (0, s * 12, 0))
    ball(0.15, (0, 0, 1.12), "Yellow", 1); box(0.18, 0.02, 0.1, (0, -0.14, 1.12), "Glass")
@model
def pantalon_toile():
    box(0.38, 0.18, 0.12, (0, 0, 0.66), "Khaki")
    for s in (1, -1): box(0.17, 0.17, 0.62, (s * 0.1, 0, 0.31), "Khaki")
@model
def pantalon_peau():
    box(0.38, 0.18, 0.12, (0, 0, 0.66), "Fur")
    for s in (1, -1): box(0.17, 0.17, 0.62, (s * 0.1, 0, 0.31), "Leather")
@model
def jambieres_bois():
    for s in (1, -1):
        for i in range(3): box(0.05, 0.04, 0.45, (s * 0.1 - 0.05 + i * 0.05, -0.08, 0.25), "Plank" if i % 2 else "Wood")
        box(0.18, 0.05, 0.03, (s * 0.1, -0.08, 0.15), "Rope"); box(0.18, 0.05, 0.03, (s * 0.1, -0.08, 0.38), "Rope")
@model
def kilt_panneau():
    box(0.4, 0.2, 0.08, (0, 0, 0.36), "Leather")
    for i in range(4): box(0.1, 0.02, 0.28, (-0.15 + i * 0.1, -0.1, 0.18), "Yellow" if i % 2 else "Metal", (5, 0, 0))
@model
def bottes():
    for s in (1, -1): box(0.11, 0.12, 0.22, (s * 0.08, 0, 0.11), "Black"); box(0.11, 0.26, 0.06, (s * 0.08, -0.07, 0.03), "Black"); box(0.115, 0.265, 0.02, (s * 0.08, -0.07, 0.01), "DarkMetal")
@model
def bottes_peau():
    for s in (1, -1): box(0.11, 0.12, 0.22, (s * 0.08, 0, 0.11), "Fur"); box(0.11, 0.26, 0.06, (s * 0.08, -0.07, 0.03), "Leather")
@model
def gants_toile():
    for s in (1, -1): box(0.09, 0.03, 0.12, (s * 0.07, 0, 0.06), "Canvas"); box(0.025, 0.03, 0.05, (s * 0.07 + s * 0.055, 0, 0.06), "Canvas", (0, s * 30, 0))
@model
def gants_cuir():
    for s in (1, -1): box(0.09, 0.03, 0.12, (s * 0.07, 0, 0.06), "Leather"); box(0.025, 0.03, 0.05, (s * 0.07 + s * 0.055, 0, 0.06), "Leather", (0, s * 30, 0))
@model
def bandana(): cyl(0.16, 0.012, (0, 0, 0.006), "Red", v=3); box(0.02, 0.02, 0.02, (0.0, 0.0, 0.015), "White")
@model
def bonnet(): ball(0.11, (0, 0, 0.0), "Wool", 2, (1, 1, 0.95)); cyl(0.112, 0.04, (0, 0, 0.01), "DarkRed", v=12); ball(0.03, (0, 0, 0.11), "Cream", 1)
@model
def casque_os(): ball(0.12, (0, 0, 0.0), "Bone", 1, (1, 1.1, 0.95)); cyl(0.02, 0.1, (0.07, 0, 0.1), "Bone", (0, 30, 0), 6, 0.0); cyl(0.02, 0.1, (-0.07, 0, 0.1), "Bone", (0, -30, 0), 6, 0.0)
@model
def casque_chantier(): ball(0.12, (0, 0, 0.0), "Yellow", 2, (1, 1.1, 0.85)); cyl(0.15, 0.012, (0, -0.02, 0.01), "Yellow", v=12); box(0.03, 0.2, 0.02, (0, 0, 0.1), "Yellow")
@model
def masque_gaz():
    ball(0.1, (0, 0, 0.1), "DarkGreen", 1, (1, 0.6, 1.1)); cyl(0.04, 0.03, (-0.05, -0.05, 0.13), "Glass", (90, 0, 0), 10); cyl(0.04, 0.03, (0.05, -0.05, 0.13), "Glass", (90, 0, 0), 10)
    cyl(0.045, 0.08, (0, -0.08, 0.04), "DarkMetal", (60, 0, 0), 10)
@model
def masque_metal():
    box(0.2, 0.06, 0.24, (0, 0, 0.12), "Rust"); box(0.12, 0.065, 0.02, (0, -0.002, 0.16), "Black");
    for x in (-0.05, 0, 0.05): box(0.01, 0.065, 0.06, (x, -0.002, 0.06), "Black")

# =====================================================================================
# INSTALLATIONS, CAISSES, MACHINES
# =====================================================================================
@model
def fourneau():
    for i in range(4): box(0.9 - i * 0.12, 0.9 - i * 0.12, 0.3, (0, 0, 0.15 + i * 0.3), "Stone" if i % 2 else "DarkStone")
    box(0.32, 0.1, 0.28, (0, -0.44, 0.35), "Black"); box(0.3, 0.02, 0.22, (0, -0.48, 0.33), "Fire"); cyl(0.12, 0.4, (0, 0, 1.35), "DarkMetal", v=8)
@model
def recycleur():
    box(1.2, 0.9, 1.0, (0, 0, 0.5), "Yellow"); box(1.22, 0.92, 0.12, (0, 0, 0.06), "DarkMetal"); box(0.8, 0.6, 0.3, (0, 0.05, 1.15), "Yellow", (0, 0, 0))
    box(0.6, 0.45, 0.02, (0, 0.05, 1.31), "Black"); box(0.3, 0.02, 0.2, (0.3, -0.46, 0.7), "Screen"); cyl(0.05, 0.04, (-0.3, -0.46, 0.7), "Red", (90, 0, 0), 10)
    for x in (-0.45, 0.45): box(0.06, 0.94, 0.06, (x, 0, 0.9), "Black")
@model
def armoire_outils():
    box(0.9, 0.45, 1.6, (0, 0, 0.8), "Red"); box(0.43, 0.02, 1.5, (-0.22, -0.23, 0.8), "DarkRed"); box(0.43, 0.02, 1.5, (0.22, -0.23, 0.8), "DarkRed")
    box(0.02, 0.03, 0.2, (-0.03, -0.25, 0.9), "LightMetal"); box(0.02, 0.03, 0.2, (0.03, -0.25, 0.9), "LightMetal"); box(0.3, 0.3, 0.12, (0, -0.1, 1.66), "Metal")
@model
def etabli():
    box(1.6, 0.7, 0.08, (0, 0, 0.86), "Plank"); legs4(1.5, 0.6, 0.82, 0.08, 0, "Wood"); box(1.4, 0.55, 0.04, (0, 0, 0.25), "Plank")
    box(0.2, 0.12, 0.12, (0.6, -0.3, 0.96), "DarkMetal"); cyl(0.012, 0.25, (0.6, -0.42, 0.96), "Metal", (90, 0, 0), 6)
    box(1.5, 0.04, 0.5, (0, 0.33, 1.15), "Wood"); box(0.03, 0.05, 0.2, (-0.4, 0.3, 1.1), "Red"); box(0.03, 0.05, 0.2, (-0.3, 0.3, 1.1), "Metal")
@model
def etabli_2():
    box(1.8, 0.8, 0.1, (0, 0, 0.9), "DarkMetal"); legs4(1.7, 0.7, 0.85, 0.08, 0, "Metal"); box(1.6, 0.65, 0.04, (0, 0, 0.3), "Metal")
    box(0.25, 0.15, 0.15, (0.65, -0.35, 1.02), "Blue"); box(0.4, 0.3, 0.3, (-0.5, 0.15, 1.1), "Yellow"); box(1.7, 0.05, 0.6, (0, 0.38, 1.25), "Grey")
@model
def etabli_3():
    box(2.0, 0.9, 0.1, (0, 0, 0.92), "DarkMetal"); box(2.0, 0.9, 0.85, (0, 0, 0.43), "Grey"); box(0.5, 0.4, 0.5, (0.6, 0.1, 1.22), "Teal")
    box(0.35, 0.02, 0.25, (0.6, -0.11, 1.25), "Screen"); box(0.3, 0.3, 0.6, (-0.6, 0.15, 1.27), "Orange"); cyl(0.04, 0.4, (-0.6, -0.1, 1.4), "Metal", (90, 0, 0), 8)
    for x in (-0.6, 0, 0.6): box(0.5, 0.02, 0.7, (x, -0.46, 0.43), "DarkMetal")
@model
def etabli_reparation():
    box(1.4, 0.7, 0.08, (0, 0, 0.85), "Plank"); legs4(1.3, 0.6, 0.81, 0.08, 0, "DarkWood"); box(0.3, 0.2, 0.25, (0.4, 0, 1.0), "Rust"); box(0.25, 0.25, 0.12, (-0.4, 0, 0.95), "Red")
    cyl(0.05, 0.5, (0.0, -0.1, 0.92), "Metal", (0, 90, 0), 8)
@model
def coffre():
    box(0.9, 0.55, 0.45, (0, 0, 0.225), "Wood"); box(0.92, 0.57, 0.14, (0, 0, 0.52), "Plank")
    for x in (-0.38, 0.38): box(0.06, 0.58, 0.6, (x, 0, 0.3), "DarkMetal")
    box(0.08, 0.04, 0.1, (0, -0.29, 0.42), "Brass")
@model
def grand_coffre():
    box(1.3, 0.7, 0.6, (0, 0, 0.3), "Wood"); box(1.32, 0.72, 0.18, (0, 0, 0.69), "Plank")
    for x in (-0.55, 0, 0.55): box(0.07, 0.73, 0.79, (x, 0, 0.39), "DarkMetal")
    box(0.1, 0.04, 0.12, (0, -0.37, 0.55), "Brass")
@model
def cache(): cyl(0.22, 0.3, (0, 0, 0.15), "Canvas", v=8, r2=0.18); cyl(0.1, 0.1, (0, 0, 0.35), "Canvas", v=8, r2=0.04); ring(0.1, 0.012, (0, 0, 0.3), "Rope", maj=10, mino=3)
@model
def sac_couchage():
    box(0.7, 1.9, 0.12, (0, 0, 0.06), "Olive"); cyl(0.12, 0.7, (0, 0.85, 0.12), "DarkGreen", (0, 90, 0), 8); box(0.68, 0.02, 0.13, (0, 0.0, 0.07), "Camo")
@model
def lit():
    box(0.9, 2.0, 0.25, (0, 0, 0.3), "Canvas"); box(0.95, 2.05, 0.08, (0, 0, 0.14), "DarkMetal"); legs4(0.9, 2.0, 0.18, 0.05, 0, "DarkMetal")
    box(0.6, 0.35, 0.1, (0, 0.75, 0.47), "White"); box(0.92, 1.1, 0.05, (0, -0.4, 0.44), "Olive")
@model
def collecteur_eau():
    cyl(0.4, 0.9, (0, 0, 0.45), "Blue", v=12); cyl(0.7, 0.3, (0, 0, 1.05), "Canvas", v=8, r2=0.1); cyl(0.42, 0.04, (0, 0, 0.9), "DarkBlue", v=12)
    cyl(0.04, 0.12, (0.4, 0, 0.15), "Metal", (0, 90, 0), 6)
@model
def barricade_piques():
    box(2.0, 0.15, 0.15, (0, 0, 0.3), "DarkWood"); box(2.0, 0.15, 0.15, (0, 0, 0.7), "DarkWood")
    for i in range(6): cyl(0.05, 1.3, (-0.9 + i * 0.36, -0.1, 0.55), "Wood", (35, 0, 0), 6, 0.0)
    for x in (-0.95, 0.95): box(0.12, 0.6, 0.12, (x, 0.15, 0.3), "DarkWood", (40, 0, 0))
@model
def piege():
    cyl(0.25, 0.02, (0, 0, 0.01), "DarkMetal", v=12); ring(0.22, 0.012, (0, 0, 0.05), "Metal", (0, 0, 0), 14, 4)
    for i in range(12): a = i * 30; cyl(0.015, 0.06, (0.22 * math.cos(math.radians(a)), 0.22 * math.sin(math.radians(a)), 0.08), "LightMetal", (0, 0, 0), 4, 0.0)
    box(0.08, 0.08, 0.01, (0, 0, 0.025), "Brass"); cyl(0.005, 0.4, (0.35, 0, 0.01), "Metal", (0, 90, 0), 4)
@model
def sacs_sable():
    for i in range(3):
        for j in range(3 - i): box(0.55, 0.32, 0.16, (-0.3 * (2 - i) / 2 + j * 0.6 - 0.3 + i * 0.3, 0, 0.08 + i * 0.16), "Canvas" if (i + j) % 2 else "Khaki")
@model
def lanterne():
    cyl(0.08, 0.04, (0, 0, 0.02), "DarkMetal", v=8); cyl(0.07, 0.16, (0, 0, 0.12), "Glass", v=8); cyl(0.03, 0.06, (0, 0, 0.12), "Fire", v=6)
    cyl(0.08, 0.06, (0, 0, 0.23), "DarkMetal", v=8, r2=0.03); ring(0.04, 0.005, (0, 0, 0.29), "DarkMetal", (90, 0, 0), 10, 3)
@model
def caisse_outils():
    box(0.6, 0.35, 0.3, (0, 0, 0.15), "Red"); box(0.62, 0.37, 0.06, (0, 0, 0.32), "DarkRed"); box(0.25, 0.04, 0.04, (0, 0, 0.38), "Black"); box(0.6, 0.36, 0.02, (0, 0, 0.12), "Black")
@model
def caisse_vivres():
    box(0.7, 0.45, 0.4, (0, 0, 0.2), "Plank"); box(0.72, 0.47, 0.04, (0, 0, 0.42), "Wood"); box(0.2, 0.46, 0.2, (0, 0, 0.2), "White"); box(0.06, 0.462, 0.14, (0, 0, 0.2), "Green")
@model
def caisse_elite():
    box(0.9, 0.5, 0.45, (0, 0, 0.225), "DarkGreen"); box(0.92, 0.52, 0.08, (0, 0, 0.48), "Camo"); box(0.3, 0.51, 0.1, (0, 0, 0.3), "Yellow")
    for x in (-0.4, 0.4): box(0.04, 0.53, 0.5, (x, 0, 0.25), "Black")
@model
def caisse_verrouillee():
    box(1.4, 0.8, 0.7, (0, 0, 0.35), "DarkMetal"); box(1.42, 0.82, 0.1, (0, 0, 0.75), "Metal"); box(0.3, 0.05, 0.2, (0, -0.42, 0.45), "Screen"); box(0.06, 0.06, 0.06, (0.2, -0.42, 0.45), "Red")
    for x in (-0.6, 0.6): box(0.08, 0.84, 0.82, (x, 0, 0.41), "Yellow")
@model
def largage():
    box(1.0, 1.0, 1.0, (0, 0, 0.5), "Blue"); box(1.02, 1.02, 0.1, (0, 0, 0.95), "DarkBlue"); box(1.02, 1.02, 0.1, (0, 0, 0.05), "DarkBlue")
    box(0.1, 1.03, 1.0, (0, 0, 0.5), "Red"); cyl(0.08, 0.3, (0, 0, 1.12), "Red", v=8)
@model
def parachute():
    bpy.ops.mesh.primitive_uv_sphere_add(segments=12, ring_count=6, radius=2.5); o = bpy.context.object
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z < 0.2], context='VERTS'); bm.to_mesh(o.data); bm.free()
    _fin(o, "Orange", (0, 0, 2.6), (0, 0, 0), (1, 1, 0.6))
    for i in range(8): a = math.radians(i * 45); cyl(0.01, 3.0, (1.1 * math.cos(a), 1.1 * math.sin(a), 1.4), "White", (math.degrees(-math.atan(1.9 / 2.8)) * math.sin(a) * 0 + 0, 0, 0), 4)
@model
def comptoir():
    box(2.0, 0.6, 1.0, (0, 0, 0.5), "Wood"); box(2.1, 0.7, 0.06, (0, 0, 1.03), "DarkWood"); box(1.9, 0.02, 0.8, (0, -0.31, 0.5), "Plank"); box(0.3, 0.25, 0.2, (0.6, 0, 1.16), "DarkMetal")
@model
def pupitre():
    box(0.6, 0.4, 0.9, (0, 0, 0.45), "DarkMetal"); box(0.65, 0.45, 0.05, (0, -0.05, 0.95), "Metal", (20, 0, 0)); box(0.4, 0.02, 0.25, (0, -0.2, 1.05), "Screen", (20, 0, 0))
    for x in (-0.15, 0, 0.15): box(0.05, 0.05, 0.02, (x, -0.1, 0.98), "Red" if x == 0 else "Green", (20, 0, 0))
@model
def lecteur():
    box(0.16, 0.06, 0.24, (0, 0, 0.12), "DarkMetal"); box(0.12, 0.02, 0.08, (0, -0.03, 0.17), "Screen"); box(0.08, 0.02, 0.01, (0, -0.035, 0.07), "Black"); cyl(0.01, 0.01, (0.05, -0.03, 0.22), "Green", (90, 0, 0), 6)
@model
def porte_bois():
    for i in range(5): box(0.18, 0.06, 2.1, (-0.36 + i * 0.18, 0, 1.05), "Plank" if i % 2 else "Wood")
    for z in (0.4, 1.7): box(0.92, 0.07, 0.12, (0, -0.01, z), "DarkWood")
    box(0.92, 0.07, 0.12, (0, -0.012, 1.05), "DarkWood", (0, 55, 0)); cyl(0.03, 0.06, (0.35, -0.05, 1.0), "DarkMetal", (90, 0, 0), 6)
@model
def porte_metal():
    box(0.95, 0.06, 2.1, (0, 0, 1.05), "Metal"); box(0.8, 0.065, 0.06, (0, 0, 0.5), "DarkMetal"); box(0.8, 0.065, 0.06, (0, 0, 1.6), "DarkMetal")
    for p in ((-0.4, 0.1), (0.4, 0.1), (-0.4, 2.0), (0.4, 2.0)): cyl(0.015, 0.07, (p[0], 0, p[1]), "DarkMetal", (90, 0, 0), 6)
    box(0.12, 0.08, 0.04, (0.35, -0.04, 1.0), "Black"); box(0.3, 0.065, 0.12, (0, 0, 1.75), "Rust")
@model
def avion():
    cyl(0.9, 9.0, (0, 0, 1.2), "LightGrey", (0, 90, 0), 10); cyl(0.9, 2.0, (5.5, 0, 1.3), "LightGrey", (0, 90, 0), 10, 0.3); cyl(0.9, 1.4, (-5.2, 0, 1.2), "LightGrey", (0, 90, 0), 10, 0.3)
    box(2.0, 12.0, 0.2, (0.5, 0, 1.4), "Grey"); box(1.2, 4.0, 0.15, (5.6, 0, 1.6), "Grey"); box(1.4, 0.15, 1.8, (5.8, 0, 2.4), "Grey", (0, -20, 0))
    for y in (-3, 3): cyl(0.4, 1.6, (1.0, y, 0.9), "DarkMetal", (0, 90, 0), 8)
    box(1.2, 1.2, 0.1, (-4.0, 0, 1.75), "Glass", (0, 20, 0)); box(9.0, 0.05, 0.25, (0, -0.9, 1.5), "Red"); box(9.0, 0.05, 0.25, (0, 0.9, 1.5), "Red")

# =====================================================================================
# MEUBLES
# =====================================================================================
@model
def sofa():
    box(2.0, 0.9, 0.4, (0, 0, 0.25), "Green"); box(2.0, 0.25, 0.5, (0, 0.33, 0.65), "Green"); box(0.22, 0.9, 0.6, (-1.0, 0, 0.35), "DarkGreen"); box(0.22, 0.9, 0.6, (1.0, 0, 0.35), "DarkGreen")
    for x in (-0.45, 0.45): box(0.85, 0.6, 0.12, (x, -0.08, 0.5), "Olive")
    legs4(1.9, 0.8, 0.06, 0.06, 0, "DarkWood")
@model
def fauteuil():
    box(0.9, 0.85, 0.4, (0, 0, 0.25), "Teal"); box(0.9, 0.22, 0.55, (0, 0.32, 0.7), "Teal"); box(0.18, 0.85, 0.6, (-0.45, 0, 0.35), "DarkBlue"); box(0.18, 0.85, 0.6, (0.45, 0, 0.35), "DarkBlue")
    box(0.6, 0.6, 0.12, (0, -0.05, 0.5), "Blue"); legs4(0.8, 0.75, 0.06, 0.06, 0, "DarkWood")
@model
def chaise():
    box(0.45, 0.45, 0.05, (0, 0, 0.45), "Wood"); legs4(0.42, 0.42, 0.43, 0.04, 0, "DarkWood"); box(0.42, 0.04, 0.45, (0, 0.2, 0.7), "Wood"); box(0.36, 0.045, 0.06, (0, 0.2, 0.62), "DarkWood")
@model
def chaise_plastique():
    box(0.46, 0.44, 0.04, (0, 0, 0.44), "White"); box(0.46, 0.05, 0.42, (0, 0.21, 0.66), "White", (-8, 0, 0))
    for sx in (-1, 1):
        for sy in (-1, 1): cyl(0.025, 0.44, (sx * 0.2, sy * 0.19, 0.22), "White", (sy * 6, -sx * 6, 0), 6)
@model
def tabouret(): cyl(0.2, 0.06, (0, 0, 0.45), "Red", v=10); cyl(0.2, 0.1, (0, 0, 0.38), "DarkRed", v=10); legs4(0.28, 0.28, 0.35, 0.04, 0, "DarkWood")
@model
def table():
    box(1.4, 0.8, 0.05, (0, 0, 0.75), "Wood"); legs4(1.3, 0.7, 0.73, 0.06, 0, "DarkWood"); box(1.25, 0.03, 0.08, (0, 0.33, 0.68), "DarkWood"); box(1.25, 0.03, 0.08, (0, -0.33, 0.68), "DarkWood")
@model
def table_salle():
    box(2.0, 1.0, 0.06, (0, 0, 0.76), "DarkWood"); legs4(1.85, 0.85, 0.73, 0.08, 0, "DarkWood"); box(1.8, 0.8, 0.08, (0, 0, 0.68), "Wood")
@model
def table_basse(): cyl(0.45, 0.04, (0, 0, 0.42), "LightWood", v=12); cyl(0.05, 0.38, (0, 0, 0.2), "DarkWood", v=8); cyl(0.25, 0.03, (0, 0, 0.015), "DarkWood", v=8)
@model
def table_chevet():
    box(0.45, 0.4, 0.55, (0, 0, 0.3), "Wood"); box(0.47, 0.42, 0.03, (0, 0, 0.59), "DarkWood"); box(0.38, 0.02, 0.18, (0, -0.205, 0.4), "LightWood"); cyl(0.015, 0.03, (0, -0.22, 0.4), "Brass", (90, 0, 0), 6)
    legs4(0.42, 0.37, 0.04, 0.04, 0, "DarkWood")
@model
def commode():
    box(1.0, 0.5, 0.9, (0, 0, 0.5), "DarkWood"); box(1.04, 0.54, 0.04, (0, 0, 0.97), "Wood")
    for z in (0.25, 0.5, 0.75): box(0.9, 0.02, 0.2, (0, -0.255, z), "Wood"); cyl(0.015, 0.03, (-0.2, -0.27, z), "Brass", (90, 0, 0), 6); cyl(0.015, 0.03, (0.2, -0.27, z), "Brass", (90, 0, 0), 6)
    legs4(0.95, 0.45, 0.06, 0.06, 0, "DarkWood")
@model
def armoire():
    box(1.0, 0.55, 1.9, (0, 0, 0.95), "Wood"); box(1.06, 0.6, 0.06, (0, 0, 1.93), "DarkWood"); box(0.48, 0.02, 1.7, (-0.25, -0.28, 0.95), "LightWood"); box(0.48, 0.02, 1.7, (0.25, -0.28, 0.95), "LightWood")
    for x in (-0.05, 0.05): cyl(0.015, 0.03, (x, -0.3, 1.0), "Brass", (90, 0, 0), 6)
@model
def etagere():
    for x in (-0.48, 0.48): box(0.03, 0.35, 1.8, (x, 0, 0.9), "Wood")
    for z in (0.05, 0.45, 0.85, 1.25, 1.65): box(0.96, 0.35, 0.03, (0, 0, z), "Wood")
    box(0.99, 0.02, 1.8, (0, 0.17, 0.9), "DarkWood")
    for i, (x, z) in enumerate(((-0.3, 0.6), (0.1, 0.6), (0.3, 1.0), (-0.2, 1.4))): box(0.12, 0.2, 0.25, (x, 0, z), ["Red", "Blue", "Green", "Cream"][i])
@model
def etagere_metal():
    for sx in (-1, 1):
        for sy in (-1, 1): box(0.04, 0.04, 1.9, (sx * 0.58, sy * 0.23, 0.95), "DarkMetal")
    for z in (0.1, 0.55, 1.0, 1.45, 1.85): box(1.2, 0.5, 0.03, (0, 0, z), "Metal")
    box(0.4, 0.35, 0.3, (-0.3, 0, 0.27), "Canvas"); box(0.3, 0.3, 0.25, (0.3, 0, 0.7), "Plank"); cyl(0.12, 0.3, (0.2, 0, 1.17), "Blue", v=8)
@model
def vitrine():
    box(1.1, 0.45, 1.8, (0, 0, 0.9), "DarkWood"); box(1.0, 0.02, 1.0, (0, -0.22, 1.25), "Glass")
    for z in (0.3, 0.55): box(1.0, 0.02, 0.2, (0, -0.225, z), "Wood"); cyl(0.015, 0.03, (0, -0.24, z), "Brass", (90, 0, 0), 6)
@model
def lit_cadre():
    box(1.4, 2.0, 0.15, (0, 0, 0.35), "Rust"); box(1.4, 0.05, 0.9, (0, 1.0, 0.6), "Rust"); box(1.4, 0.05, 0.6, (0, -1.0, 0.45), "Rust")
    legs4(1.4, 2.0, 0.35, 0.05, 0, "Rust"); box(1.3, 1.9, 0.15, (0, 0, 0.5), "Cream")
    for x in (-0.4, 0, 0.4): cyl(0.015, 0.8, (x, 1.0, 0.6), "Rust", (0, 0, 0), 6)
@model
def banquette():
    box(1.9, 0.8, 0.35, (0, 0, 0.3), "Pink"); box(1.9, 0.2, 0.4, (0, 0.3, 0.65), "Pink"); box(0.15, 0.8, 0.55, (-0.95, 0, 0.4), "DarkRed"); box(0.15, 0.8, 0.55, (0.95, 0, 0.4), "DarkRed")
    legs4(1.85, 0.75, 0.12, 0.06, 0, "DarkWood")
@model
def television():
    box(0.8, 0.45, 0.6, (0, 0, 0.3), "DarkWood"); box(0.62, 0.02, 0.45, (-0.05, -0.23, 0.32), "Screen"); for_k = [cyl(0.025, 0.03, (0.32, -0.23, z), "LightGrey", (90, 0, 0), 8) for z in (0.4, 0.3)]
    cyl(0.005, 0.3, (0.1, 0.1, 0.72), "Metal", (0, 30, 0), 4); cyl(0.005, 0.3, (-0.1, 0.1, 0.72), "Metal", (0, -30, 0), 4)
@model
def horloge(): cyl(0.15, 0.04, (0, 0, 0.02), "DarkWood", (0, 0, 0), 12); cyl(0.13, 0.042, (0, 0, 0.021), "Cream", v=12); box(0.01, 0.1, 0.01, (0, 0.04, 0.045), "Black"); box(0.07, 0.01, 0.01, (0.03, 0, 0.046), "Black")
@model
def lampe_huile():
    cyl(0.07, 0.03, (0, 0, 0.015), "Brass", v=10); cyl(0.06, 0.08, (0, 0, 0.07), "Brass", v=10); cyl(0.045, 0.16, (0, 0, 0.19), "Glass", v=10, r2=0.03); cyl(0.012, 0.03, (0, 0, 0.15), "Fire", v=6)
    ring(0.045, 0.006, (0.0, 0.0, 0.3), "Brass", (90, 0, 0), 10, 3)
@model
def bureau_ecole():
    box(0.7, 0.5, 0.03, (0, 0, 0.72), "LightWood"); box(0.66, 0.46, 0.12, (0, 0, 0.63), "Grey")
    for sx in (-1, 1): box(0.04, 0.45, 0.04, (sx * 0.3, 0, 0.03), "DarkMetal"); box(0.04, 0.04, 0.6, (sx * 0.3, 0, 0.32), "DarkMetal")
@model
def pouf(): cyl(0.3, 0.38, (0, 0, 0.21), "Teal", v=12); cyl(0.29, 0.06, (0, 0, 0.42), "DarkBlue", v=12); legs4(0.35, 0.35, 0.03, 0.04, 0, "DarkWood")
@model
def panneau_sol():
    box(0.3, 0.04, 0.6, (0, -0.12, 0.3), "Yellow", (-18, 0, 0)); box(0.3, 0.04, 0.6, (0, 0.12, 0.3), "Yellow", (18, 0, 0)); box(0.12, 0.005, 0.12, (0, -0.15, 0.35), "Black", (-18, 0, 45))
@model
def chariot_outils():
    box(0.8, 0.45, 0.9, (0, 0, 0.55), "Red"); for_d = [box(0.76, 0.02, 0.15, (0, -0.23, z), "DarkRed") for z in (0.3, 0.5, 0.7, 0.9)]
    for x in (-0.3, 0.3):
        for y in (-0.15, 0.15): wheel(0.05, 0.03, (x, y, 0.05), (90, 0, 0))
    box(0.04, 0.5, 0.04, (-0.45, 0, 1.0), "Metal")
@model
def chariot_soudure():
    box(0.6, 0.4, 0.08, (0, 0, 0.3), "DarkMetal"); cyl(0.12, 0.9, (-0.12, 0, 0.8), "Green", v=10); cyl(0.12, 0.9, (0.15, 0, 0.8), "Red", v=10)
    cyl(0.04, 0.08, (-0.12, 0, 1.28), "Brass", v=6); cyl(0.04, 0.08, (0.15, 0, 1.28), "Brass", v=6); wheel(0.15, 0.06, (0, 0.24, 0.15)); wheel(0.15, 0.06, (0, -0.24, 0.15))
    box(0.04, 0.5, 1.0, (-0.32, 0, 0.75), "DarkMetal"); ring(0.12, 0.012, (0.32, 0, 0.7), "Black", (0, 90, 0), 10, 3)
@model
def etau():
    box(0.25, 0.12, 0.08, (0, 0, 0.04), "Blue"); box(0.08, 0.12, 0.14, (0.08, 0, 0.15), "Blue"); box(0.08, 0.12, 0.14, (-0.05, 0, 0.15), "Blue")
    cyl(0.012, 0.25, (-0.17, 0, 0.15), "Metal", (0, 90, 0), 6); box(0.01, 0.13, 0.06, (0.035, 0, 0.2), "DarkMetal")
@model
def sac_ciment(): box(0.6, 0.4, 0.14, (0, 0, 0.07), "Cream"); box(0.3, 0.405, 0.1, (0, 0, 0.07), "Red"); box(0.6, 0.4, 0.13, (0.02, 0.0, 0.2), "Cream", (0, 0, 8))
@model
def bac_plastique():
    box(0.6, 0.4, 0.3, (0, 0, 0.15), "Blue"); box(0.62, 0.42, 0.04, (0, 0, 0.32), "DarkBlue"); box(0.12, 0.42, 0.03, (0.2, 0, 0.32), "Black"); box(0.12, 0.42, 0.03, (-0.2, 0, 0.32), "Black")
@model
def pneu(): ring(0.3, 0.11, (0, 0, 0.11), "Rubber", (0, 0, 0), 16, 6); cyl(0.2, 0.18, (0, 0, 0.11), "DarkMetal", v=10)
@model
def borne_incendie():
    cyl(0.12, 0.6, (0, 0, 0.3), "Red", v=10); cyl(0.14, 0.06, (0, 0, 0.03), "DarkRed", v=10); ball(0.12, (0, 0, 0.62), "Red", 1, (1, 1, 0.6)); cyl(0.03, 0.06, (0, 0, 0.72), "DarkRed", v=6)
    for a in (0, 180): cyl(0.05, 0.12, (0.15 * math.cos(math.radians(a)), 0.15 * math.sin(math.radians(a)), 0.42), "DarkRed", (0, 90, a), 8)
@model
def poele_fut():
    cyl(0.3, 0.9, (0, 0, 0.45), "Rust", v=12)
    for z in (0.2, 0.7): ring(0.305, 0.015, (0, 0, z), "DarkMetal", (0, 0, 0), 12, 4)
    box(0.25, 0.05, 0.18, (0, -0.29, 0.4), "Black"); box(0.2, 0.02, 0.12, (0, -0.31, 0.38), "Fire"); cyl(0.06, 0.8, (0.15, 0, 1.25), "DarkMetal", v=8)
@model
def rideau_metal():
    for i in range(14): box(3.0, 0.06, 0.2, (0, 0.03 * (i % 2), 0.1 + i * 0.2), "Metal" if i % 3 else "Rust")
    box(3.2, 0.3, 0.35, (0, 0.1, 2.95), "DarkMetal")
@model
def benne():
    box(2.0, 1.2, 1.1, (0, 0, 0.6), "Green", (0, 0, 0)); box(2.05, 1.25, 0.1, (0, 0, 0.1), "DarkGreen"); box(2.0, 0.7, 0.06, (0, 0.3, 1.2), "Black", (12, 0, 0)); box(2.0, 0.7, 0.06, (0, -0.3, 1.2), "Black", (-12, 0, 0))
    for x in (-0.8, 0.8): wheel(0.1, 0.06, (x, -0.55, 0.1), (90, 0, 0))
@model
def poubelle():
    cyl(0.28, 0.85, (0, 0, 0.43), "Metal", v=12, r2=0.3); cyl(0.32, 0.06, (0, 0, 0.88), "DarkMetal", v=12); cyl(0.06, 0.04, (0, 0, 0.93), "DarkMetal", v=8)
    for z in (0.25, 0.6): ring(0.29, 0.012, (0, 0, z), "LightMetal", (0, 0, 0), 12, 3)

# =====================================================================================
# VÉHICULES (épaves rouillées)
# =====================================================================================
def car(body, w=1.8, l=4.4, cab=True, pickup=False, tall=False, wrecked=True):
    h0 = 0.35; bh = 0.65 if not tall else 0.85
    box(l, w, bh, (0, 0, h0 + bh / 2), body); box(l * 0.98, w * 1.01, 0.1, (0, 0, h0 + 0.05), "Rust")
    box(0.2, w * 0.9, 0.2, (l / 2, 0, h0 + 0.2), "DarkMetal"); box(0.2, w * 0.9, 0.2, (-l / 2, 0, h0 + 0.2), "DarkMetal")
    for y in (-w * 0.35, w * 0.35): box(0.04, 0.25, 0.14, (l / 2 + 0.02, y, h0 + bh * 0.7), "Cream"); box(0.04, 0.25, 0.1, (-l / 2 - 0.02, y, h0 + bh * 0.7), "Red")
    if cab:
        cl = l * (0.35 if pickup else 0.5); cx = l * (0.12 if pickup else -0.02); ch = 0.6 if not tall else 0.8
        box(cl, w * 0.92, ch, (cx, 0, h0 + bh + ch / 2), body); box(cl * 0.9, w * 0.94, ch * 0.7, (cx, 0, h0 + bh + ch * 0.48), "Screen")
        box(cl, w * 0.92, 0.06, (cx, 0, h0 + bh + ch), body)
    if pickup:
        box(l * 0.45, 0.06, 0.4, (-l * 0.25, w / 2 - 0.03, h0 + bh + 0.2), body); box(l * 0.45, 0.06, 0.4, (-l * 0.25, -w / 2 + 0.03, h0 + bh + 0.2), body); box(0.06, w, 0.4, (-l / 2 + 0.03, 0, h0 + bh + 0.2), body)
        box(0.6, 0.5, 0.3, (-l * 0.3, 0.2, h0 + bh + 0.15), "Plank")
    for x in (-l * 0.32, l * 0.32):
        for y in (-w / 2, w / 2): wheel(0.36, 0.25, (x, y, 0.36 if not (wrecked and x < 0 and y > 0) else 0.3), (90, 0, 0), "Rubber", "Rust")
    if wrecked:
        box(0.5, 0.02, 0.3, (l * 0.1, -w / 2 - 0.01, h0 + bh * 0.5), "Rust"); box(0.3, 0.02, 0.25, (-l * 0.2, w / 2 + 0.01, h0 + bh * 0.4), "Rust"); box(0.4, 0.5, 0.02, (l * 0.3, 0.2, h0 + bh + 0.01), "Rust")
@model
def epave_berline(): car("Blue")
@model
def epave_berline2(): car("Cream")
@model
def epave_pickup(): car("Red", 1.9, 5.0, True, True)
@model
def epave_pickup2(): car("Olive", 1.9, 5.0, True, True)
@model
def epave_suv(): car("DarkGreen", 1.95, 4.6, True, False, True)
@model
def voiture_bachee():
    car("Grey", 1.8, 4.4, True, False, False, False)
    box(4.5, 1.9, 0.9, (0, 0, 1.2), "Canvas"); box(2.4, 1.85, 0.6, (0, 0, 1.8), "Canvas")
@model
def camion_militaire():
    box(6.5, 2.4, 0.3, (0, 0, 0.9), "DarkMetal")
    box(1.8, 2.4, 1.6, (2.4, 0, 1.85), "Camo"); box(1.2, 2.3, 0.8, (3.3, 0, 1.3), "Camo"); box(1.0, 2.35, 0.6, (2.6, 0, 2.3), "Screen"); box(0.1, 1.6, 0.6, (3.9, 0, 1.4), "DarkMetal")
    box(4.3, 2.4, 0.9, (-1.0, 0, 1.5), "Camo"); box(4.3, 2.5, 1.6, (-1.0, 0, 2.6), "Olive")
    for k in range(4): ring(1.2, 0.03, (-2.8 + k * 1.2, 0, 2.4), "DarkMetal", (90, 0, 0), 10, 3)
    for x in (2.6, -0.4, -2.0):
        for y in (-1.15, 1.15): wheel(0.55, 0.4, (x, y, 0.55), (90, 0, 0), "Rubber", "DarkMetal")

# =====================================================================================
if __name__ == "__main__":
    for name, fn in MODELS.items():
        if ONLY and name not in ONLY: continue
        bpy.ops.wm.read_factory_settings(use_empty=True); _mats.clear(); parts = []
        fn(); finish(name)
