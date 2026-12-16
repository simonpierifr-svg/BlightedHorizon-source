# Animaux low poly à squelette (style cubique des personnages Kenney) : loup, cerf, biche, sanglier, âne.
# Pièces rigides liées à des os (corps, cou, tête, queue, cuisses, jarrets), animations faites ici à la main :
# idle, walk, run, eat, attack, creep (loup), die. Regard vers -Y (vers +Z dans Unity), sol à z = 0.
# Usage : blender -b --factory-startup -P animaux.py -- <dossier de sortie> [espèces...]
import bpy, sys, os, math
from mathutils import Vector, Euler

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else ["/tmp/animaux"]
OUT = args[0]; ONLY = set(args[1:]); os.makedirs(OUT, exist_ok=True)
FPS = 30

PAL = {
    "Fur": (0.45, 0.43, 0.42), "FurLight": (0.72, 0.7, 0.66), "FurDark": (0.22, 0.21, 0.21),
    "Deer": (0.52, 0.33, 0.18), "DeerLight": (0.85, 0.76, 0.6), "DeerDark": (0.3, 0.19, 0.11),
    "Boar": (0.3, 0.22, 0.16), "BoarDark": (0.16, 0.12, 0.09), "Snout": (0.62, 0.42, 0.38),
    "Donkey": (0.5, 0.47, 0.44), "DonkeyLight": (0.82, 0.8, 0.76), "DonkeyDark": (0.2, 0.19, 0.18),
    "Antler": (0.78, 0.7, 0.55), "Tusk": (0.92, 0.9, 0.82), "Hoof": (0.12, 0.1, 0.09), "Eye": (0.04, 0.03, 0.03),
    "Nose": (0.08, 0.07, 0.07), "Pack": (0.5, 0.34, 0.18), "Strap": (0.25, 0.16, 0.1), "Cloth": (0.42, 0.5, 0.3), "Tongue": (0.7, 0.3, 0.3),
}
_m = {}
def M(n):
    if n in _m: return _m[n]
    m = bpy.data.materials.new(n); c = PAL[n]; m.diffuse_color = (*c, 1); m.use_nodes = True
    m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*c, 1); _m[n] = m; return m

parts = []  # (objet, os)
def box(bone, sx, sy, sz, loc, mat, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1); o = bpy.context.object
    o.scale = (sx, sy, sz); o.location = loc; o.rotation_euler = Euler([math.radians(a) for a in rot])
    o.data.materials.append(M(mat)); parts.append((o, bone)); return o
def cone(bone, r1, r2, h, loc, mat, rot=(0, 0, 0), v=6):
    bpy.ops.mesh.primitive_cone_add(vertices=v, radius1=r1, radius2=r2, depth=h); o = bpy.context.object
    o.location = loc; o.rotation_euler = Euler([math.radians(a) for a in rot]); o.data.materials.append(M(mat)); parts.append((o, bone)); return o

# ---------------------------------------------------------------------------------------------
def build(sp):
    """Construit l'animal : renvoie les positions des os."""
    P = SPECIES[sp]; c, cl, cd = P["col"]
    L, W, D, leg = P["L"], P["W"], P["D"], P["leg"]
    z0 = leg + D / 2                       # centre du corps
    yf, yb = -L / 2, L / 2                 # avant, arrière
    bones = {}
    bones["Root"] = ((0, 0, 0), (0, 0, 0.25), None)
    bones["Spine"] = ((0, yb * 0.8, z0), (0, yf * 0.8, z0), "Root")
    # corps : torse, ventre clair, croupe
    box("Spine", W, L, D, (0, 0, z0), c); box("Spine", W * 0.8, L * 0.8, D * 0.2, (0, 0, z0 - D * 0.45), cl)
    box("Spine", W * 1.04, L * 0.35, D * 1.05, (0, yf + L * 0.2, z0 + D * 0.03), c)  # garrot
    for k in P.get("extra_body", []): k(c, cl, cd, L, W, D, z0)
    # cou et tête
    ny, nz = yf + 0.06, z0 + D * 0.25; nl = P["neck"]; na = math.radians(P["neck_ang"])
    neck_end = (0, ny - math.cos(na) * nl, nz + math.sin(na) * nl)
    bones["Neck"] = ((0, ny, nz), neck_end, "Spine")
    nw = W * 0.55
    box("Neck", nw, nl * 1.1, nw, (0, (ny + neck_end[1]) / 2, (nz + neck_end[2]) / 2), c, (math.degrees(na) - 0, 0, 0))
    hs = P["head"]; hx, hy, hz = neck_end
    head_end = (0, hy - hs * 1.4, hz)
    bones["Head"] = ((0, hy, hz), head_end, "Neck")
    box("Head", hs * 0.95, hs, hs * 0.95, (0, hy - hs * 0.35, hz + hs * 0.1), c)
    sn = P["snout"]; box("Head", hs * sn[0], hs * sn[1], hs * sn[2], (0, hy - hs * 0.85 - hs * sn[1] * 0.3, hz - hs * 0.08), P.get("snout_col", cl))
    box("Head", hs * 0.3, 0.03, hs * 0.18, (0, hy - hs * 0.85 - hs * sn[1] * 0.8, hz - hs * 0.0), "Nose")
    for s in (-1, 1):
        box("Head", 0.02, hs * 0.12, hs * 0.12, (s * hs * 0.48, hy - hs * 0.6, hz + hs * 0.25), "Eye")
        e = P["ear"]; box("Head", e[0], e[1], e[2], (s * (hs * 0.32 + e[0] * 0.3), hy - hs * 0.1, hz + hs * 0.5 + e[2] * 0.45), cd if P.get("dark_ear") else c, (P.get("ear_tilt", 10), s * 15, 0))
    for k in P.get("extra_head", []): k(c, cl, cd, hs, hy, hz)
    # queue
    tl = P["tail"]; ty, tz = yb, z0 + D * 0.3
    bones["Tail"] = ((0, ty, tz), (0, ty + tl * 0.7, tz - tl * 0.7), "Spine")
    box("Tail", P["tail_w"], tl * 0.75, P["tail_w"], (0, ty + tl * 0.3, tz - tl * 0.3), P.get("tail_col", c), (45, 0, 0))
    # pattes (cuisse + jarret + sabot/patte)
    lw = P["leg_w"]
    for name, x, y in (("FL", -W * 0.3, yf + L * 0.14), ("FR", W * 0.3, yf + L * 0.14), ("BL", -W * 0.3, yb - L * 0.14), ("BR", W * 0.3, yb - L * 0.14)):
        top = z0 - D * 0.1; knee = leg * 0.5
        bones["Thigh" + name] = ((x, y, top), (x, y, knee), "Spine")
        bones["Shin" + name] = ((x, y, knee), (x, y, 0.0), "Thigh" + name)
        box("Thigh" + name, lw * 1.25, lw * 1.35, top - knee + 0.05, (x, y, (top + knee) / 2), c)
        box("Shin" + name, lw, lw, knee, (x, y, knee / 2 + 0.02), P.get("leg_col", c))
        box("Shin" + name, lw * 1.1, lw * 1.25, 0.06, (x, y - 0.01, 0.03), P.get("foot", "Hoof"))
    return bones

# ---------------------------------------------------------------------------------------------
def antlers(c, cl, cd, hs, hy, hz):
    for s in (-1, 1):
        base = Vector((s * hs * 0.3, hy - hs * 0.15, hz + hs * 0.5))
        segs = [(0.5, 25, 20), (0.45, 45, -10), (0.4, 60, -30)]
        p = base
        for i, (l, out, back) in enumerate(segs):
            d = Vector((s * math.sin(math.radians(out)) * 0.6, math.sin(math.radians(back)) * 0.5, math.cos(math.radians(out)))).normalized() * l * hs * 1.6
            mid = p + d / 2
            cone("Head", 0.035 - i * 0.008, 0.025 - i * 0.006, d.length, mid, "Antler", (0, 0, 0), 5)
            o = parts[-1][0]; o.rotation_mode = 'QUATERNION'; o.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(d)
            # andouiller vers l'avant
            tip = p + d * 0.6; t2 = Vector((0, -0.5, 0.6)).normalized() * hs * 0.45
            cone("Head", 0.02, 0.008, t2.length, tip + t2 / 2, "Antler", (0, 0, 0), 4); o = parts[-1][0]; o.rotation_mode = 'QUATERNION'; o.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(t2)
            p = p + d
def tusks(c, cl, cd, hs, hy, hz):
    for s in (-1, 1):
        cone("Head", 0.022, 0.004, hs * 0.35, (s * hs * 0.28, hy - hs * 1.05, hz - hs * 0.05), "Tusk", (-35, s * 25, 0), 5)
def mane(c, cl, cd, L, W, D, z0):
    box("Spine", W * 0.25, L * 0.9, D * 0.15, (0, 0, z0 + D * 0.55), cd)  # crinière dorsale / soies
def wolf_ruff(c, cl, cd, L, W, D, z0):
    box("Spine", W * 1.15, L * 0.3, D * 1.15, (0, -L / 2 + L * 0.12, z0 + D * 0.05), cl)
def pack(c, cl, cd, L, W, D, z0):
    box("Spine", W * 1.25, L * 0.4, D * 0.5, (0, 0, z0 + D * 0.55), "Cloth")
    for s in (-1, 1): box("Spine", W * 0.35, L * 0.35, D * 0.6, (s * W * 0.72, 0.02, z0 + D * 0.15), "Pack")
    box("Spine", W * 1.3, 0.06, D * 1.3, (0, 0.15, z0 + 0.0), "Strap")
def donkey_mane(c, cl, cd, hs, hy, hz):
    box("Head", hs * 0.15, hs * 0.5, hs * 0.35, (0, hy + hs * 0.1, hz + hs * 0.45), cd)

SPECIES = {
    "loup": dict(col=("Fur", "FurLight", "FurDark"), L=1.05, W=0.32, D=0.34, leg=0.5, neck=0.25, neck_ang=35, head=0.24, snout=(0.55, 0.7, 0.45),
                 ear=(0.07, 0.04, 0.13), ear_tilt=0, tail=0.45, tail_w=0.1, tail_col="FurDark", leg_w=0.07, foot="FurDark", extra_body=[wolf_ruff], dark_ear=True),
    "cerf": dict(col=("Deer", "DeerLight", "DeerDark"), L=1.55, W=0.45, D=0.55, leg=0.95, neck=0.55, neck_ang=55, head=0.3, snout=(0.6, 0.75, 0.55),
                 ear=(0.1, 0.04, 0.18), ear_tilt=-20, tail=0.15, tail_w=0.08, tail_col="DeerLight", leg_w=0.08, extra_head=[antlers]),
    "biche": dict(col=("Deer", "DeerLight", "DeerDark"), L=1.35, W=0.38, D=0.48, leg=0.85, neck=0.5, neck_ang=55, head=0.26, snout=(0.6, 0.75, 0.55),
                  ear=(0.1, 0.04, 0.19), ear_tilt=-20, tail=0.14, tail_w=0.07, tail_col="DeerLight", leg_w=0.07),
    "sanglier": dict(col=("Boar", "BoarDark", "BoarDark"), L=1.2, W=0.5, D=0.55, leg=0.36, neck=0.15, neck_ang=10, head=0.36, snout=(0.6, 0.8, 0.6),
                     ear=(0.08, 0.04, 0.12), ear_tilt=15, tail=0.25, tail_w=0.04, leg_w=0.08, snout_col="Snout", extra_body=[mane], extra_head=[tusks], dark_ear=True),
    "ane": dict(col=("Donkey", "DonkeyLight", "DonkeyDark"), L=1.5, W=0.52, D=0.6, leg=0.75, neck=0.5, neck_ang=45, head=0.36, snout=(0.65, 0.85, 0.6),
                ear=(0.09, 0.05, 0.32), ear_tilt=-15, tail=0.5, tail_w=0.05, tail_col="DonkeyDark", leg_w=0.1, extra_body=[pack], extra_head=[donkey_mane], dark_ear=True),
}

# ---------------------------------------------------------------------------------------------
LEGS = ["FL", "FR", "BL", "BR"]
def clip(name, frames, pose_fn, arm):
    """Crée l'action « name » : pose_fn(t, pb) règle les os pour l'instant t (0..1)."""
    act = bpy.data.actions.new(name); act.use_fake_user = True; arm.animation_data.action = act
    for f in range(frames + 1):
        t = f / frames
        for pb in arm.pose.bones: pb.rotation_euler = (0, 0, 0); pb.location = (0, 0, 0)
        pose_fn(t, arm.pose.bones)
        for pb in arm.pose.bones:
            pb.keyframe_insert("rotation_euler", frame=f + 1); pb.keyframe_insert("location", frame=f + 1)
    return act

def R(pb, x=0, y=0, z=0): pb.rotation_euler = (math.radians(x), math.radians(y), math.radians(z))

def gait(t, B, amp, phases, shin, bob, pitch=0.0, head=0.0, low=0.0, sp=None):
    w = 2 * math.pi
    for leg in LEGS:
        ph = phases[leg]; s = math.sin(w * (t + ph))
        R(B["Thigh" + leg], amp * s)
        R(B["Shin" + leg], -shin * max(0.0, math.cos(w * (t + ph))) - (shin * 0.6 if low else 0))
    B["Root"].location = (0, -low + bob * abs(math.sin(w * t)), 0)
    R(B["Spine"], pitch * math.sin(w * t))
    R(B["Neck"], head * math.sin(w * t * 2) - low * 40)
    R(B["Head"], head * 0.5 * math.sin(w * t * 2 + 1) + low * 20)
    R(B["Tail"], 15 * math.sin(w * t * 2))

def animate(sp, arm):
    P = SPECIES[sp]; leg = P["leg"]; wolf = sp == "loup"
    diag = {"FL": 0.0, "BR": 0.0, "FR": 0.5, "BL": 0.5}
    gallop = {"FL": 0.0, "FR": 0.08, "BL": 0.5, "BR": 0.58}
    acts = []
    acts.append(clip("idle", 60, lambda t, B: (R(B["Spine"], 1.2 * math.sin(2 * math.pi * t)), R(B["Neck"], 4 * math.sin(2 * math.pi * t)),
                                               R(B["Head"], 0, 0, 18 * math.sin(2 * math.pi * t)), R(B["Tail"], 0, 0, 20 * math.sin(4 * math.pi * t))), arm))
    acts.append(clip("walk", 30, lambda t, B: gait(t, B, 24, diag, 35, leg * 0.03, 1.5, 4), arm))
    acts.append(clip("run", 18, lambda t, B: gait(t, B, 46, gallop, 55, leg * 0.12, 7, 6), arm))
    def eat(t, B):
        k = min(1.0, t * 4) if t < 0.5 else min(1.0, (1 - t) * 4)
        R(B["Neck"], -(60 if sp != "sanglier" else 25) * k); R(B["Head"], -20 * k + 6 * math.sin(t * 2 * math.pi * 6) * k)
        R(B["Tail"], 0, 0, 15 * math.sin(4 * math.pi * t))
        for l in ("FL", "FR"): R(B["Thigh" + l], -6 * k)
    acts.append(clip("eat", 60, eat, arm))
    def attack(t, B):
        k = math.sin(math.pi * min(1.0, t * 1.4))
        B["Root"].location = (0, leg * 0.08 * k, 0)
        R(B["Spine"], -8 * k); R(B["Neck"], 25 * k - 10); R(B["Head"], (-35 if sp == "sanglier" else -15) * k)
        for l in ("FL", "FR"): R(B["Thigh" + l], -30 * k); R(B["Shin" + l], 30 * k)
        for l in ("BL", "BR"): R(B["Thigh" + l], 15 * k)
    acts.append(clip("attack", 24, attack, arm))
    if wolf: acts.append(clip("creep", 36, lambda t, B: gait(t, B, 16, diag, 25, 0.0, 0.5, 2, low=leg * 0.25), arm))
    def die(t, B):
        k = min(1.0, t * 1.6); k = k * k * (3 - 2 * k)
        R(B["Root"], 0, 0, 0); B["Root"].rotation_euler = (0, 0, 0)
        B["Root"].rotation_euler = (0, math.radians(88 * k), 0)  # bascule sur le flanc (axe de l'os racine : vertical → le long du corps après rotation)
        B["Root"].location = (0, P["W"] * 0.5 * k - leg * 0.0, 0)
        R(B["Neck"], -20 * k); R(B["Head"], -10 * k)
        for i, l in enumerate(LEGS): R(B["Thigh" + l], (20 if i % 2 else -20) * k); R(B["Shin" + l], -25 * k)
    acts.append(clip("die", 36, die, arm))
    return acts

# ---------------------------------------------------------------------------------------------
def make(sp):
    global parts
    bpy.ops.wm.read_factory_settings(use_empty=True); _m.clear(); parts = []
    scn = bpy.context.scene; scn.render.fps = FPS
    bones = build(sp)
    # squelette
    ad = bpy.data.armatures.new("Squelette"); arm = bpy.data.objects.new("Armature", ad); scn.collection.objects.link(arm)
    bpy.context.view_layer.objects.active = arm; bpy.ops.object.mode_set(mode='EDIT')
    eb = {}
    order = ["Root", "Spine", "Neck", "Head", "Tail"] + [p + l for l in LEGS for p in ("Thigh", "Shin")]
    for n in order:
        h, t, par = bones[n]; b = ad.edit_bones.new(n); b.head = h; b.tail = t; b.roll = 0
        if par: b.parent = eb[par]
        eb[n] = b
    # os racine : axe X = monde X, Y vertical. On l'aligne pour que sa rotation Y (le long de l'os) fasse basculer sur le flanc :
    eb["Root"].head = (0, 0, bones["Spine"][0][2]); eb["Root"].tail = (0, -0.3, bones["Spine"][0][2])
    bpy.ops.object.mode_set(mode='OBJECT')
    for pb in arm.pose.bones: pb.rotation_mode = 'XYZ'
    # maillage : pièces liées rigidement à leur os
    for o, bone in parts:
        bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        vg = o.vertex_groups.new(name=bone); vg.add([v.index for v in o.data.vertices], 1.0, 'REPLACE')
    bpy.ops.object.select_all(action='DESELECT')
    for o, _ in parts: o.select_set(True)
    bpy.context.view_layer.objects.active = parts[0][0]; bpy.ops.object.join()
    body = bpy.context.view_layer.objects.active; body.name = "Corps"
    for p in body.data.polygons: p.use_smooth = False
    body.parent = arm; md = body.modifiers.new("Squelette", 'ARMATURE'); md.object = arm
    arm.animation_data_create()
    acts = animate(sp, arm)
    arm.animation_data.action = bpy.data.actions.get("idle")
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, sp + ".fbx"), use_selection=False, object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_ALL',
                             add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True,
                             bake_anim_simplify_factor=0.0, mesh_smooth_type='FACE', path_mode='STRIP')
    print("ANIMAL", sp, [a.name for a in acts])

for sp in SPECIES:
    if ONLY and sp not in ONLY: continue
    make(sp)
