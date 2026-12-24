"""Mouvements des bras à la première personne, animés dans Blender puis relevés à 60 images par seconde.

Le bras droit est une vraie chaîne d'articulations (buste > épaule > coude > poignet > main) posée aux distances d'un corps
humain ; on anime les articulations, jamais l'arme : les arcs, le retard du poignet et le poids viennent du bras lui-même.
La main gauche est animée à part (place de la paume, orientation, poing, saisie du manche).

  python mouvements.py <sortie.json> [fichier.blend]

Repère de Blender : x à droite, y devant, z en haut, origine = l'œil. Angles en degrés.
Piste : « instant:valeur » de 0 à 1 ; suffixe qui règle l'arrivée sur la clé :
  !  accélère jusqu'à la clé (coup porté)     ^  part d'un coup puis freine     ~  dépasse puis revient     =  vitesse constante
"""
import bpy, sys, json, math
from mathutils import Vector, Matrix, Quaternion

SORTIE = sys.argv[1]
FPS = 60
PIVOT = {"B": (0, -.12, -.35), "E": (.19, -.08, -.20), "C": (.24, .12, -.42), "P": (.15, .38, -.22), "M": (.15, .42, -.21)}
CLIPS = []

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene; sc.render.fps = FPS
def vide(nom, parent, monde, base):
    o = bpy.data.objects.new(nom, None); sc.collection.objects.link(o); o.empty_display_size = .05; o.parent = parent
    o.location = Vector(monde) - Vector(base); o["repos"] = tuple(o.location); return o
O = {}; prec = None; pb = (0, 0, 0)
for k, n in (("B", "Buste"), ("E", "Épaule"), ("C", "Coude"), ("P", "Poignet"), ("M", "Main droite")):
    O[k] = vide(n, prec, PIVOT[k], pb); prec = O[k]; pb = PIVOT[k]
O["G"] = vide("Main gauche", None, (0, 0, 0), (0, 0, 0))
for p in ("w", "p", "m"): O["G"][p] = 0.0
epaule0 = Vector(PIVOT["E"]); prise0 = Vector(PIVOT["M"])

EASE = {"!": ("CUBIC", "EASE_IN"), "^": ("CUBIC", "EASE_OUT"), "~": ("BACK", "EASE_OUT"), "=": ("LINEAR", "AUTO")}
def courbes(act):
    for l in act.layers:
        for s in l.strips:
            for b in s.channelbags: yield from b.fcurves

def clip(nom, duree, boucle=False, libre=None, **pistes):
    """anime puis relève un mouvement ; libre : trajectoire de la main droite tenue dans l'œil, [(instant, (droite, haut, devant), (tangage, lacet, roulis), arrivée)]"""
    M0 = O["M"]; par0 = M0.parent; M0.rotation_mode = "XYZ"
    if libre: M0.parent = None
    n = max(2, round(duree * FPS)); sc.frame_start = 0; sc.frame_end = n
    for o in O.values():
        o.animation_data_clear(); o.location = o["repos"]; o.rotation_euler = (0, 0, 0)
    for p in ("w", "p", "m"): O["G"][p] = 0.0
    if "G_tx" in pistes or "G_w" in pistes:                      # main gauche au repos : hors de l'image, sous l'épaule
        for a, v in (("G_tx", "0:-.24 1:-.24"), ("G_ty", "0:.12 1:.12"), ("G_tz", "0:-.62 1:-.62"), ("G_w", "0:1 1:1")): pistes.setdefault(a, v)
    arrivees = {}
    if libre:
        M0.rotation_mode = "QUATERNION"; prec = None; C = Matrix(((1, 0, 0), (0, 0, 1), (0, 1, 0)))
        for t, d, (rx, ry, rz), *e in libre:
            q = (C @ (Matrix.Rotation(math.radians(ry), 3, "Y") @ Matrix.Rotation(math.radians(rx), 3, "X") @ Matrix.Rotation(math.radians(rz), 3, "Z")) @ C).to_quaternion()
            if prec and q.dot(prec) < 0: q.negate()
            prec = q; tr = min(1., t + (.018 if 0 < t < 1 else 0)) * n; M0.location = Vector((d[0], d[2], d[1])) + prise0; M0.keyframe_insert("location", frame=t * n); M0.rotation_quaternion = q; M0.keyframe_insert("rotation_quaternion", frame=tr)
            if e:
                for i in range(4): arrivees[(M0.name, "rotation_quaternion", i, round(tr, 3))] = e[0]; arrivees[(M0.name, "location", i, round(t * n, 3))] = e[0]
    for cle, txt in pistes.items():
        j, c = cle.split("_"); o = O[j]
        if c in "wpm": chemin, i, f = f'["{c}"]', -1, 1.0
        elif c[0] == "t": chemin, i, f = "location", "xyz".index(c[1]), 1.0
        else: chemin, i, f = "rotation_euler", "xyz".index(c[-1]), math.pi / 180
        base = o["repos"][i] if chemin == "location" else 0.0
        for m in txt.split():
            s = m[-1] if m[-1] in EASE else ""; t, v = m.rstrip("!^~=").split(":"); im = float(t) * n; v = float(v) * f + base
            if i < 0: o[c] = v; o.keyframe_insert(chemin, frame=im)
            else: getattr(o, chemin)[i] = v; o.keyframe_insert(chemin, index=i, frame=im)
            if s: arrivees[(o.name, chemin, max(i, 0), round(im, 3))] = s
    for o in O.values():
        if not o.animation_data or not o.animation_data.action: continue
        o.animation_data.action.name = f"{nom} · {o.name}"; o.animation_data.action.use_fake_user = True
        for fc in courbes(o.animation_data.action):
            ks = fc.keyframe_points
            for k in ks: k.interpolation = "BEZIER"; k.handle_left_type = k.handle_right_type = "AUTO_CLAMPED"
            for a, b in zip(ks, ks[1:]):
                s = arrivees.get((o.name, fc.data_path, fc.array_index, round(b.co.x, 3)))
                if s: a.interpolation, a.easing = EASE[s]
            if boucle: fc.modifiers.new("CYCLES")
            fc.update()
    vals = []
    for im in range(n + 1):
        sc.frame_set(im); bpy.context.view_layer.update()
        M = O["M"].matrix_world; d = M.translation - prise0; q = M.to_quaternion(); e = O["E"].matrix_world.translation - epaule0
        g = O["G"]; gp = g.matrix_world.translation; gq = g.matrix_world.to_quaternion()
        U = lambda v: [v.x, v.z, v.y]; Q = lambda q: [-q.x, -q.z, -q.y, q.w]   # Blender (main droite) -> Unity (main gauche)
        vals += [round(x, 5) for x in U(d) + Q(q) + U(e) + [g["w"]] + U(gp) + Q(gq) + [g["p"], 0]]
    if libre: M0.parent = par0; M0.rotation_mode = "XYZ"; M0.location = M0["repos"]
    CLIPS.append(dict(nom=nom, duree=duree, boucle=boucle, n=n + 1, v=vals))

# ------------------------------------------------------------------ coups
# Poses tenues dans l'espace de l'œil (x droite, y haut, z devant) : (instant, main, axe de l'outil, tranchant, arrivée).
# La main mène, l'outil arrive 20 ms plus tard ; le buste tourne avant tout le monde. Le jeu passe de la pose de repos à ces poses (voie m).
RETARD = .03
def coup(nom, duree, poses, buste="", tete="", entree=.12, sortie=.72, arrivee=1.):
    n = round(duree * FPS); sc.frame_start = 0; sc.frame_end = n
    for o in O.values(): o.animation_data_clear(); o.location = o["repos"]; o.rotation_euler = (0, 0, 0)
    M = O["M"]; par = M.parent; M.parent = None; M.rotation_mode = "QUATERNION"; prec = None; ar = {}
    for t, p, ax, tr, *e in poses:
        z = Vector(ax).normalized(); y = Vector(tr); y = (y - z * y.dot(z)).normalized(); x = y.cross(z)               # base de Unity : z = manche, y = tranchant
        C = Matrix(((1, 0, 0), (0, 0, 1), (0, 1, 0))); R = C @ Matrix((x, y, z)).transposed() @ C; q = R.to_quaternion()
        if prec and q.dot(prec) < 0: q.negate()
        prec = q; M.location = (p[0], p[2], p[1]); M.keyframe_insert("location", frame=t * n); tr_ = min(1., t + (RETARD if 0 < t < 1 else 0)) * n
        M.rotation_quaternion = q; M.keyframe_insert("rotation_quaternion", frame=tr_)
        if e: ar[("location", round(t * n, 3))] = e[0]; ar[("rotation_quaternion", round(tr_, 3))] = e[0]
    for c, txt in (("z", buste), ("x", tete)):
        i = "xyz".index(c)
        for m in txt.split():
            s_ = m[-1] if m[-1] in EASE else ""; t, v = m.rstrip("!^~=").split(":"); O["B"].rotation_euler[i] = math.radians(float(v)); O["B"].keyframe_insert("rotation_euler", index=i, frame=float(t) * n)
            if s_: ar[(i, round(float(t) * n, 3))] = s_
    for o in (M, O["B"]):
        if not o.animation_data or not o.animation_data.action: continue
        o.animation_data.action.name = f"{nom} · {o.name}"; o.animation_data.action.use_fake_user = True
        for fc in courbes(o.animation_data.action):
            ks = fc.keyframe_points
            for k in ks: k.interpolation = "BEZIER"; k.handle_left_type = k.handle_right_type = "AUTO_CLAMPED"
            for a, b in zip(ks, ks[1:]):
                e = ar.get((fc.data_path if o is M else fc.array_index, round(b.co.x, 3)))
                if e: a.interpolation, a.easing = EASE[e]
            fc.update()
    vals = []; li = lambda t, a, b: 1. if b <= a else (lambda x: x * x * (3 - 2 * x))(min(1, max(0, (t - a) / (b - a))))
    for im in range(n + 1):
        sc.frame_set(im); bpy.context.view_layer.update(); t = im / n; W = M.matrix_world; d = W.translation; q = W.to_quaternion(); e = O["E"].matrix_world.translation - epaule0
        k = li(t, 0, entree) * (1 - li(t, sortie, 1) if arrivee else 1)
        vals += [round(x, 5) for x in (d.x, d.z, d.y, -q.x, -q.z, -q.y, q.w, e.x, e.z, e.y, 0, -.24, -.62, .12, 0, 0, 0, 1, 0, k)]
    M.rotation_mode = "XYZ"; M.parent = par; M.location = M["repos"]; CLIPS.append(dict(nom=nom, duree=duree, boucle=False, n=n + 1, v=vals))

R0 = ((.14, -.18, .42), (-.3, .85, -.05), (-.45, 0, 1))
def famille(nom, d, dh, droite, gauche, haut, bz):
    """droite/gauche : poses armé, passage, impact, suite, retour ; haut : armé, impact, suite"""
    for cote, P, s in (("droite", droite, 1), ("gauche", gauche, -1)):
        a, m, i, f, r = P; coup(f"{nom}_{cote}", d, [(0, *R0), (.15, *a), (.19, *a), (.255, *m, "!"), (.3, *i, "="), (.4, *f, "^"), (.5, *f), (.8, *r), (1, *R0)], f"0:0 .13:{-bz*s} .27:{bz*s}! .42:{bz*1.1*s} .85:0 1:0", f"0:0 .15:{bz*.3} .3:{-bz*.5}! .5:{-bz*.3} .85:0 1:0")
    a, i, f = haut; coup(nom + "_charge", .5, [(0, *R0), (.75, *a), (1, *a)], f"0:0 1:{-bz}", f"0:0 1:{bz*.6}", .55, 1, 0)
    coup(nom + "_haut", .72, [(0, *a), (.02, *a), (.12, *i, "!"), (.22, *f, "^"), (.36, *f), (.78, *R0), (1, *R0)], f"0:{-bz} .1:{bz*.8}! .3:{bz} .85:0 1:0", f"0:{bz*.6} .1:{-bz}! .3:{-bz*1.1} .85:0 1:0", 0, .6)
famille("taille", .62, .72,
    (((.24, -.04, .37), (.32, .92, -.22), (-.35, .25, .9)), ((.17, -.06, .5), (.05, .75, .66), (-.62, -.3, .75)), ((.06, -.11, .57), (-.32, .32, .89), (-.75, -.62, -.1)), ((-.06, -.2, .5), (-.64, -.06, .77), (-.55, -.8, .0)), ((.1, -.2, .44), (-.5, .75, .3), (-.4, -.1, .9))),
    (((-.05, -.08, .42), (-.72, .68, .1), (.3, .2, .93)), ((.02, -.09, .52), (-.4, .6, .7), (.62, -.25, .74)), ((.1, -.12, .57), (.08, .34, .94), (.85, -.52, .05)), ((.23, -.2, .5), (.58, .0, .81), (.62, -.7, .0)), ((.17, -.2, .44), (.1, .85, .35), (.1, -.1, 1))),
    (((.17, .06, .33), (.12, .86, -.5), (-.05, .5, .86)), ((.07, -.12, .58), (-.1, .26, .96), (-.05, -.96, .26)), ((.05, -.23, .5), (-.3, .0, .95), (-.12, -.99, .05))), 12)
famille("lourd", .85, .9,
    (((.21, -.06, .4), (.36, .9, -.15), (-.35, .2, .9)), ((.15, -.08, .5), (.05, .78, .62), (-.6, -.3, .75)), ((.07, -.13, .55), (-.3, .36, .88), (-.75, -.62, -.1)), ((-.04, -.22, .49), (-.64, -.02, .77), (-.55, -.8, .0)), ((.1, -.2, .45), (-.4, .75, .5), (-.4, -.1, .9))),
    (((.0, -.1, .43), (-.66, .74, .1), (.3, .2, .93)), ((.05, -.1, .5), (-.36, .64, .68), (.62, -.25, .74)), ((.11, -.14, .55), (.06, .38, .92), (.85, -.52, .05)), ((.2, -.22, .49), (.55, .0, .83), (.62, -.7, .0)), ((.15, -.19, .45), (.0, .85, .5), (.1, -.1, 1))),
    (((.14, .03, .36), (.1, .9, -.42), (-.05, .42, .9)), ((.07, -.13, .56), (-.08, .3, .95), (-.05, -.95, .3)), ((.06, -.24, .49), (-.28, .04, .95), (-.12, -.99, .05))), 16)
famille("lame", .5, .6,
    (((.25, -.07, .38), (.66, .72, .2), (-.5, .2, .84)), ((.18, -.08, .5), (.42, .5, .76), (-.8, -.1, .6)), ((.05, -.12, .57), (-.12, .3, .95), (-.85, -.5, .05)), ((-.1, -.18, .48), (-.76, .08, .64), (-.5, -.75, -.1)), ((.1, -.2, .43), (-.5, .78, .3), (-.4, -.1, .9))),
    (((-.08, -.07, .4), (-.82, .55, .16), (.35, .15, .92)), ((0, -.09, .51), (-.46, .42, .78), (.82, -.05, .56)), ((.1, -.12, .57), (.08, .3, .95), (.85, -.45, .1)), ((.25, -.18, .48), (.68, .1, .72), (.6, -.7, .1)), ((.17, -.19, .43), (.15, .9, .3), (.1, -.1, 1))),
    (((.18, .04, .34), (.18, .88, -.42), (-.05, .42, .9)), ((.07, -.12, .57), (-.1, .24, .97), (-.05, -.97, .24)), ((.05, -.23, .5), (-.32, -.02, .94), (-.12, -.99, .05))), 10)
# lance : la hampe se couche contre la hanche, puis tout le corps pousse droit devant ; la pointe reste sur la ligne du regard
for cote, x, y in (("droite", .15, -.2), ("gauche", .08, -.23)):
    V = lambda z, dx=0, dy=0, h=.16: ((x + dx, y + dy, z), (-.12, h, 1), (0, 1, 0)); coup("pique_" + cote, .6, [(0, *R0), (.14, *V(.3)), (.19, *V(.28)), (.3, *V(.63, -.05, .05, .1), "!"), (.38, *V(.61, -.05, .05, .1)), (.66, *V(.38)), (1, *R0)], "0:0 .15:-16 .29:16! .42:16 .85:0 1:0", "0:0 .29:-6 .85:0 1:0", .14, .66)
V = lambda z, dx=0, dy=0, h=.16: ((.16 + dx, -.19 + dy, z), (-.12, h, 1), (0, 1, 0))
coup("pique_charge", .5, [(0, *R0), (.75, *V(.25)), (1, *V(.24))], "0:0 1:-20", "0:0 1:2", .5, 1, 0); coup("pique_haut", .72, [(0, *V(.24)), (.12, *V(.66, -.06, .06, .08), "!"), (.24, *V(.64, -.06, .06, .08)), (.6, *V(.38)), (1, *R0)], "0:-20 .1:20! .3:20 .85:0 1:0", "0:2 .1:-8! .85:0 1:0", 0, .55)
# poings nus : garde, direct du droit, direct du gauche (écarts depuis la garde)
Z = ((0, 0, 0), (0, 0, 0))
clip("poing_droit", .42, libre=[(0, *Z), (.15, (.03, 0, -.08), (0, 0, 0)), (.32, (-.1, .1, .27), (4, -4, 34), "!"), (.42, (-.09, .09, .24), (4, -4, 30)), (.85, *Z), (1, *Z)], B_z="0:0 .16:-12 .32:22! .46:18 1:0",
     G_tx="0:-.24 .2:-.13 .7:-.13 1:-.24", G_ty="0:.12 .2:.3 .7:.3 1:.12", G_tz="0:-.62 .2:-.19 .7:-.2 1:-.62", G_rx="0:55 1:55", G_rz="0:-18 1:-18", G_ry="0:-55 1:-55", G_p="0:1 1:1")
clip("poing_gauche", .42, libre=[(0, *Z), (.3, (.03, .02, -.05), (0, 0, 0)), (1, *Z)], B_z="0:0 .16:9 .32:-20! .46:-17 1:0",
     G_tx="0:-.24 .14:-.17 .32:-.03! .42:-.04 .7:-.14 1:-.24", G_ty="0:.12 .14:.27 .32:.6! .42:.57 .7:.3 1:.12", G_tz="0:-.62 .14:-.23 .32:-.1! .42:-.11 .7:-.25 1:-.62", G_rx="0:50 .32:4 .42:6 1:50", G_ry="0:-50 .32:0! .5:-10 1:-50", G_p="0:1 1:1")
# bousculade : la paume gauche part de la hanche et frappe à plat, l'arme se range contre l'épaule
clip("bousculade", .5, libre=[(0, *Z), (.28, (.05, -.03, -.09), (-14, 6, -10)), (.5, (.045, -.03, -.08), (-12, 5, -8)), (.88, *Z), (1, *Z)], B_z="0:0 .1:10 .3:-24! .42:-20 .85:1 1:0", B_x="0:0 .3:-7 1:0",
     G_tx="0:-.24 .1:-.2 .27:-.02! .4:-.03 1:-.26", G_ty="0:.12 .1:.18 .27:.62! .4:.56 1:.12", G_tz="0:-.62 .1:-.3 .27:-.13! .4:-.14 1:-.62", G_rx="0:20 .22:62 .4:60 1:10", G_rz="0:-10 .27:-14 1:0", G_p="0:.4 .2:.05 .45:.08 1:.4")

# ------------------------------------------------------------------ gestes
GX, GY, GZ = "0:-.24 {a}:{x} {b}:{x} 1:-.24", "0:.12 {a}:{y} {b}:{y} 1:.12", "0:-.62 {a}:{z} {b}:{z} 1:-.62"
# trois bouchées : la main monte sous le menton, la nourriture bascule vers la bouche, arrachement sec, on mâche plus bas
bo, ma = ((-.075, .05, -.12), (-30, -12, 16)), ((-.06, -.005, -.07), (-10, -6, 8))
clip("manger", 1.6, libre=[(0, *Z), (.15, *bo), (.2, *bo), (.25, *ma, "^"), (.34, *ma), (.42, *bo), (.46, *bo), (.51, *ma, "^"), (.6, *ma), (.67, *bo), (.71, *bo), (.76, *ma, "^"), (.84, *ma), (1, *Z)], B_x="0:0 .2:2 .25:-1 .42:2 .51:-1 .67:2 .76:-1 1:0")
# boire : le goulot arrive à la bouche, le coude se lève, on renverse de plus en plus
clip("boire", 1.6, libre=[(0, *Z), (.17, (-.07, .02, -.1), (-28, -8, 10)), (.28, (-.075, .04, -.1), (-58, -8, 8)), (.5, (-.075, .06, -.09), (-76, -8, 7)), (.72, (-.075, .075, -.08), (-88, -8, 6)), (.82, (-.05, .0, -.05), (-20, -5, 5), "^"), (1, *Z)], B_x="0:0 .5:4 .74:5 .85:-1 1:0")
# bandage : l'avant-bras gauche se présente en travers, la droite tourne quatre fois autour en serrant, puis tire
tr = [(.2 + .58 * i / 32, (-.175 + .055 * math.cos(2 * math.pi * i / 8) + .05 * i / 32, .0 + .05 * math.sin(2 * math.pi * i / 8), .03 + .03 * math.cos(2 * math.pi * i / 8)), (0, -10, 24 * math.sin(2 * math.pi * i / 8)), "=") for i in range(33)]
clip("bandage", 2.0, libre=[(0, *Z), (.12, (-.1, .02, .02), (0, -10, 0))] + tr + [(.85, (-.03, .06, .0), (0, -10, 10), "^"), (.89, (-.03, .055, .0), (0, -10, 10)), (1, *Z)],
     G_tx=GX.format(a=.15, b=.84, x="-.01"), G_ty=GY.format(a=.15, b=.84, y=".44"), G_tz=GZ.format(a=.15, b=.84, z="-.15"), G_rx="0:20 .15:14 .78:14 .83:20 1:10", G_ry="0:60 .15:120 .84:118 1:60", G_rz="0:-10 .15:-52 .84:-52 1:-10", G_p="0:.3 .15:.55 .78:.75 .84:.95 1:.4")
# piqûre : l'avant-bras gauche se tend, l'injecteur monte, s'abat dans le bras, on maintient le temps de l'injection, on retire
clip("piqure", 1.5, libre=[(0, *Z), (.16, (-.05, .06, -.03), (0, 0, -6)), (.3, (-.155, .15, -.01), (-14, 0, -14)), (.35, (-.157, .155, -.012), (-16, 0, -14)), (.405, (-.165, .055, .0), (8, 0, -18), "!"), (.44, (-.165, .06, .0), (6, 0, -18)), (.6, (-.165, .055, .0), (8, 0, -18)), (.7, (-.165, .054, .0), (8, 0, -18)), (.77, (-.12, .13, -.01), (-6, 0, -8), "^"), (1, *Z)], B_x="0:0 .33:3 .42:-4! .7:-3 1:0",
     G_tx=GX.format(a=.2, b=.82, x="-.01"), G_ty=GY.format(a=.2, b=.82, y=".44"), G_tz=GZ.format(a=.2, b=.82, z="-.17"), G_rx="0:20 .2:14 .82:14 1:10", G_ry="0:60 .2:120 .4:118 .82:120 1:60", G_rz="0:-10 .2:-52 .82:-52 1:-10", G_p="0:.3 .2:.6 .4:.95 .75:.7 1:.4")
# lancer : armé près de l'oreille, le buste se déroule, la main fouette ; l'objet part à 0,55
clip("lancer", .75, libre=[(0, *Z), (.18, (.03, .06, -.03), (-10, 0, 0)), (.36, (.11, .2, -.1), (-42, 10, -12)), (.45, (.115, .205, -.12), (-48, 10, -14)), (.55, (-.02, .13, .2), (28, -6, 8), "!"), (.7, (-.13, -.1, .1), (66, -14, 20), "^"), (1, *Z)], B_z="0:0 .3:-14 .52:14! .66:17 1:0", B_x="0:0 .3:5 .54:-9! .7:-10 1:0",
     G_tx="0:-.24 .28:-.16 .42:-.17 .62:-.28 1:-.24", G_ty="0:.12 .28:.52 .42:.5 .62:.16 1:.12", G_tz="0:-.62 .28:-.08 .42:-.12 .62:-.5 1:-.62", G_rx="0:0 .28:14 .5:0 1:0", G_p="0:.3 .28:.12 .6:.5 1:.4")
clip("utiliser", .8, B_x="0:0 .4:-6 1:0", M_ty="0:0 .4:.1 .55:.105 1:0", M_tx="0:0 .4:-.06 1:0", M_tz="0:0 .4:.02 1:0", P_x="0:0 .22:8 .42:-24 .55:-20 1:0", P_z="0:0 .42:16 1:0")

# ------------------------------------------------------------------ sorties : l'arme monte de la hanche, dépasse un peu sa place, se stabilise
clip("sortir_outil", .55, M_tz="0:-.36 .42:.02^ .62:-.008 .8:.002 1:0", M_tx="0:.09 .45:-.008^ .7:0 1:0", M_ty="0:-.16 .45:.012^ .7:0 1:0", P_x="0:-52 .34:-20 .55:9 .76:-3 1:0", P_y="0:34 .5:-6 .75:2 1:0", B_z="0:-10 .5:2 1:0")
clip("sortir_poing", .5, M_tz="0:-.3 .4:.018^ .62:-.006 1:0", M_tx="0:.1 .42:-.006^ 1:0", M_ty="0:-.22 .45:.02^ .7:0 1:0", P_x="0:-58 .3:-28 .52:7 .74:-2 1:0", P_y="0:22 .45:-4 .75:1 1:0", P_z="0:-16 .45:2 1:0")
clip("sortir_longue", .7, M_tz="0:-.34 .42:.015^ .62:-.01 .82:.002 1:0", M_tx="0:.05 .45:-.01 .75:0 1:0", M_ty="0:-.1 .45:.012 .75:0 1:0", P_x="0:38 .28:26 .5:-7 .72:2.5 1:0", P_y="0:46 .3:24 .52:-6 .75:2 1:0", P_z="0:24 .5:-3 1:0", B_z="0:-9 .5:2 1:0")
clip("sortir_objet", .45, M_tz="0:-.28 .5:.012^ .75:-.003 1:0", M_ty="0:-.14 .5:.006^ 1:0", P_x="0:-36 .5:5 .78:-1 1:0", P_z="0:-14 .55:2 1:0")

# ------------------------------------------------------------------ recul : 40 ms pour monter, le reste pour redescendre en oscillant
clip("recul_poing", .34, M_ty="0:0 .1:-.045^ .45:.006 .7:0 1:0", M_tz="0:0 .14:.02^ .5:-.002 1:0", P_x="0:0 .13:15^ .4:3 .58:-2 .78:.5 1:0", P_y="0:0 .14:3 .5:-.6 1:0", C_x="0:0 .12:4^ .5:0 1:0")
clip("recul_longue", .3, B_z="0:0 .16:-1.6^ .6:0 1:0", M_ty="0:0 .1:-.036^ .42:.004 .7:0 1:0", M_tz="0:0 .16:.006 .5:-.001 1:0", P_x="0:0 .13:4.2^ .42:.4 .6:-.7 1:0", P_y="0:0 .15:-1.6 .5:.4 1:0")
clip("recul_lourde", .62, B_z="0:0 .1:-4.5^ .45:.6 1:0", B_x="0:0 .1:3^ .5:0 1:0", M_ty="0:0 .07:-.08^ .3:-.02 .45:.008 .7:0 1:0", M_tz="0:0 .1:.022^ .4:-.003 1:0", P_x="0:0 .1:12^ .34:3.5 .5:-2 .72:.5 1:0", P_y="0:0 .1:-3.5 .45:.8 1:0")

# ------------------------------------------------------------------ rechargements : ce que l'arme subit quand la main gauche travaille dessus
clip("rech_chargeur", 2.4, M_tz="0:0 .13:0 .165:-.014! .22:.008 .3:0 .6:0 .665:.004 .69:.019! .74:-.004 .8:0 1:0", M_ty="0:0 .15:0 .2:-.008 .3:0 1:0", P_x="0:0 .13:0 .165:-3.5! .22:2 .32:0 .62:0 .69:4.5! .75:-1.4 .82:0 1:0",
     P_y="0:0 .3:-3 .46:-5 .6:-2 .8:0 .87:4 1:0", P_z="0:0 .3:2 .46:3.5 .62:0 1:0", B_z="0:0 .35:-3 .55:-2 .8:0 1:0")
clip("rech_cartouches", 2.6, P_x="0:0 .08:-1 .3:1.2 .34:-1.8 .4:0 .55:1.2 .59:-1.8 .65:0 .8:1 .86:-2 .92:2.5! 1:0", P_y="0:0 .1:-2 .5:-3 .85:-1 1:0", M_ty="0:0 .32:0 .345:.007 .4:0 .57:0 .595:.007 .65:0 .9:0 .94:-.012! 1:0", B_z="0:0 .2:-3 .45:-1.5 .7:-3 1:0")
clip("rech_bascule", 2.6, P_x="0:0 .03:3 .09:-9! .14:-4 .3:-5 .5:-6 .86:-4 .93:7! .97:-1.5 1:0", M_tz="0:0 .09:-.018! .15:-.006 .85:-.004 .93:.022! .97:-.003 1:0", P_y="0:0 .12:5 .8:4 .93:-3! 1:0", B_z="0:0 .3:-3 .6:-1 1:0")
clip("rech_barillet", 2.6, P_y="0:0 .05:14 .1:-9! .16:-2 .3:-4 .6:-4 .88:-3 .945:13! 1:0", P_x="0:0 .1:3 .2:0 .34:2 .37:-1 .6:2 .63:-1 .95:-2 1:0", M_tx="0:0 .1:-.008 .3:0 .945:.012! 1:0", B_z="0:0 .3:-2 1:0")

# ------------------------------------------------------------------ course : une foulée complète (deux pas), l'arme basse, le buste contrebalance
clip("course_outil", .64, True, B_z="0:-8 .5:8 1:-8", B_y="0:2 .25:-1 .5:-2 .75:1 1:2", E_x="0:-14 .25:-6 .5:10 .75:-2 1:-14", C_x="0:4 .25:14 .5:22 .75:12 1:4", P_x="0:-26 .25:-32 .5:-22 .75:-30 1:-26", P_y="0:10 .5:20 1:10",
     M_tz="0:-.02 .14:-.045 .36:-.01 .5:-.02 .64:-.045 .86:-.01 1:-.02", M_ty="0:.02 .5:-.05 1:.02", M_tx="0:.02 .5:.05 1:.02")
clip("course_poing", .64, True, B_z="0:-7 .5:7 1:-7", P_x="0:-34 .14:-38 .36:-32 .5:-35 .64:-39 .86:-32 1:-34", P_z="0:24 .5:30 1:24", P_y="0:-10 .5:-6 1:-10", M_tz="0:-.03 .14:-.055 .36:-.022 .5:-.03 .64:-.055 .86:-.022 1:-.03", M_tx="0:-.035 .25:-.02 .5:-.005 .75:-.02 1:-.035", M_ty="0:-.05 .5:-.075 1:-.05")
clip("course_longue", .64, True, B_z="0:-6 .5:6 1:-6", P_x="0:-15 .14:-18.5 .36:-13 .5:-15 .64:-18.5 .86:-13 1:-15", P_z="0:33 .5:39 1:33", P_y="0:-25 .5:-20 1:-25", M_tz="0:-.01 .14:-.036 .36:0 .5:-.01 .64:-.036 .86:0 1:-.01", M_tx="0:-.03 .25:-.015 .5:0 .75:-.015 1:-.03", M_ty="0:-.05 .5:-.07 1:-.05")
clip("course_objet", .64, True, B_z="0:-7 .5:7 1:-7", E_x="0:-9 .5:9 1:-9", C_x="0:2 .5:16 1:2", M_tz="0:-.03 .14:-.05 .36:-.02 .5:-.03 .64:-.05 .86:-.02 1:-.03", M_ty="0:.01 .5:-.05 1:.01", P_y="0:4 .5:9 1:4")

# ------------------------------------------------------------------ attente : on regarde ce qu'on tient
clip("voir_outil", 3.2, M_tx="0:0 .14:-.05 .8:-.055 1:0", M_tz="0:0 .14:.045 .5:.05 .8:.04 1:0", M_ty="0:0 .14:-.03 .8:-.03 1:0", P_y="0:0 .18:-52 .4:-56 .56:44 .74:48 1:0", P_x="0:0 .18:-10 .42:-6 .58:-14 .76:-10 1:0", P_z="0:0 .2:10 .56:-12 .76:-10 1:0")
clip("voir_poing", 3.0, M_tx="0:0 .15:-.03 .8:-.035 1:0", M_tz="0:0 .15:.035 .8:.03 1:0", M_ty="0:0 .15:-.05 .8:-.05 1:0", P_y="0:0 .18:-46 .4:-50 .55:36 .74:40 1:0", P_x="0:0 .18:12 .42:15 .56:10 .76:12 1:0", P_z="0:0 .2:26 .42:28 .56:-20 .76:-18 1:0")
clip("voir_longue", 3.4, M_tx="0:0 .15:-.03 .8:-.03 1:0", M_tz="0:0 .15:.035 .8:.03 1:0", P_y="0:0 .18:-30 .42:-34 .57:22 .76:24 1:0", P_x="0:0 .18:9 .42:11 .57:6 .76:7 1:0", P_z="0:0 .2:18 .42:20 .57:-9 .76:-8 1:0")

json.dump(dict(fps=FPS, clips=CLIPS), open(SORTIE, "w"), separators=(",", ":"), ensure_ascii=False)
print(len(CLIPS), "mouvements,", sum(c["n"] for c in CLIPS), "images")
if len(sys.argv) > 2: bpy.ops.wm.save_as_mainfile(filepath=sys.argv[2])
