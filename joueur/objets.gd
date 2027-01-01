class_name ObjetsJoueur
extends RefCounted
## Données des objets du sac, recettes, et modèles 3D (ceux de import/ quand ils existent, sinon construits ici).
## effet : "soin" (valeur = santé, posé sur l'avant-bras), "manger", "boire", "munitions" (arme), "lancer", "" (sert à fabriquer)

const CASES := 9            ## cases libres ; les 3 dernières de la grille montrent les réserves des trois armes
const LISTE := {
	"bandage": {"nom": "Bandage", "texte": "Un tissu propre, serré sur la plaie. Rend 35 points de santé.", "pile": 5, "modele": "", "effet": "soin", "valeur": 35.0},
	"bandage_propre": {"nom": "Bandage propre", "texte": "Désinfecté à l'alcool. Rend 75 points de santé.", "pile": 3, "modele": "", "effet": "soin", "valeur": 75.0},
	"tissu": {"nom": "Tissu", "texte": "Des chiffons encore solides. Sert à fabriquer.", "pile": 10, "modele": "", "effet": "", "valeur": 0.0},
	"alcool": {"nom": "Alcool", "texte": "Désinfecte, et brûle très bien. Sert à fabriquer.", "pile": 5, "modele": "", "effet": "", "valeur": 0.0},
	"ferraille": {"nom": "Ferraille", "texte": "Tôle, tube et boulons. Sert à fabriquer.", "pile": 10, "modele": "", "effet": "", "valeur": 0.0},
	"poudre": {"nom": "Poudre", "texte": "Une boîte restée au sec. Sert à fabriquer.", "pile": 5, "modele": "", "effet": "", "valeur": 0.0},
	"conserve": {"nom": "Conserve", "texte": "Des haricots froids. Rend 15 points de santé.", "pile": 4, "modele": "", "effet": "manger", "valeur": 15.0},
	"eau": {"nom": "Eau", "texte": "Le souffle revient, et 5 points de santé.", "pile": 4, "modele": "", "effet": "boire", "valeur": 5.0},
	"cocktail": {"nom": "Cocktail incendiaire", "texte": "Se lance à la main. Le sol brûle pendant 6 secondes.", "pile": 3, "modele": "", "effet": "lancer", "valeur": 0.0},
	"cartouches_fusil_assaut": {"nom": "Balles de fusil d'assaut", "texte": "Réserve du fusil d'assaut.", "pile": 240, "modele": "bh_munitions_fusil", "effet": "munitions", "arme": 0, "lot": 30, "valeur": 0.0},
	"cartouches_pistolet": {"nom": "Balles de pistolet", "texte": "Réserve du pistolet.", "pile": 96, "modele": "", "effet": "munitions", "arme": 1, "lot": 8, "valeur": 0.0},
	"cartouches_fusil_pompe": {"nom": "Cartouches de chasse", "texte": "Réserve du fusil de chasse.", "pile": 48, "modele": "", "effet": "munitions", "arme": 2, "lot": 4, "valeur": 0.0},
}
const MUNITIONS: Array[String] = ["cartouches_fusil_assaut", "cartouches_pistolet", "cartouches_fusil_pompe"]
## La recette "cartouches" vaut pour l'arme choisie : le résultat est MUNITIONS[arme], en quantité n[arme].
const RECETTES := [
	{"id": "bandage", "donne": "bandage", "n": 1, "cout": {"tissu": 2}},
	{"id": "bandage_propre", "donne": "bandage_propre", "n": 1, "cout": {"bandage": 1, "alcool": 1}},
	{"id": "cartouches", "donne": "", "n": [15, 10, 5], "cout": {"ferraille": 1, "poudre": 1}},
	{"id": "cocktail", "donne": "cocktail", "n": 1, "cout": {"alcool": 1, "tissu": 1}},
]

static func fiche(id: String) -> Dictionary: return LISTE.get(id, {})
static func existe(id: String) -> bool: return LISTE.has(id)
static func ids() -> Array: return LISTE.keys()

# ---------------------------------------------------------------- modèles (mètres, posés sur y = 0)

const T := "res://joueur/textures/"
static var _mat: Dictionary = {}

static func vider() -> void: _mat.clear()

static func _matiere(nom: String) -> StandardMaterial3D:
	if _mat.has(nom): return _mat[nom]
	var m := StandardMaterial3D.new(); m.roughness = 0.8; m.metallic_specular = 0.4
	match nom:
		"etiquette": m.albedo_texture = load(T + "etiquettes.jpg"); m.roughness = 0.62
		"gaze", "gaze_propre":
			m.albedo_color = Color(0.70, 0.665, 0.57) if nom == "gaze" else Color(0.86, 0.86, 0.83); m.roughness = 0.95; m.cull_mode = BaseMaterial3D.CULL_DISABLED
			m.normal_enabled = true; m.normal_texture = load(T + "manche_normal.png"); m.normal_scale = 0.8; m.uv1_scale = Vector3(1.0, 1.0, 1.0) * 0.6
		"papier": m.albedo_color = Color(0.20, 0.33, 0.30); m.roughness = 0.7
		"tissu", "tissu2": m.albedo_texture = load(T + "manche_base.jpg"); m.albedo_color = Color(1.25, 1.15, 1.0) if nom == "tissu" else Color(1.5, 1.05, 0.85); m.normal_enabled = true; m.normal_texture = load(T + "manche_normal.png"); m.roughness = 0.95; m.cull_mode = BaseMaterial3D.CULL_DISABLED; m.uv1_triplanar = true; m.uv1_scale = Vector3.ONE * 5.0
		"verre", "verre_brun":
			m.albedo_color = Color(0.62, 0.74, 0.70, 0.34) if nom == "verre" else Color(0.16, 0.075, 0.025, 0.86); m.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA; m.roughness = 0.06; m.metallic_specular = 0.75; m.cull_mode = BaseMaterial3D.CULL_BACK
		"alcool": m.albedo_color = Color(0.55, 0.60, 0.56, 0.5); m.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA; m.roughness = 0.1
		"eau": m.albedo_color = Color(0.52, 0.66, 0.72, 0.55); m.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA; m.roughness = 0.12; m.metallic_specular = 0.7
		"bouchon": m.albedo_color = Color(0.10, 0.20, 0.30); m.roughness = 0.45
		"bouchon_noir": m.albedo_color = Color(0.035, 0.035, 0.04); m.roughness = 0.5
		"fer_blanc": m.albedo_color = Color(0.62, 0.62, 0.60); m.metallic = 1.0; m.roughness = 0.34
		"tole": m.albedo_texture = load("res://import/Barrel_01/Barrel_01_DefaultHDMaterial_base.jpg") if ResourceLoader.exists("res://import/Barrel_01/Barrel_01_DefaultHDMaterial_base.jpg") else null; m.metallic = 0.75; m.roughness = 0.55; m.albedo_color = Color(0.9, 0.82, 0.76); m.uv1_triplanar = true; m.uv1_scale = Vector3.ONE * 4.0
		"acier": m.albedo_color = Color(0.34, 0.33, 0.32); m.metallic = 1.0; m.roughness = 0.42
		"rouille": m.albedo_color = Color(0.30, 0.15, 0.085); m.metallic = 0.3; m.roughness = 0.85
		"laiton": m.albedo_color = Color(0.72, 0.52, 0.24); m.metallic = 1.0; m.roughness = 0.3
		"cuivre": m.albedo_color = Color(0.62, 0.33, 0.20); m.metallic = 1.0; m.roughness = 0.32
		"cartouche": m.albedo_color = Color(0.42, 0.045, 0.035); m.roughness = 0.5
	_mat[nom] = m; return m

## Solide de révolution vertical : profil [[hauteur, rayon], …] ; bande = part de la texture (v haut, v bas).
static func tour(profil: Array, n := 28, bande := Vector2(0, 1)) -> ArrayMesh:
	var k := profil.size(); var nor: Array[Vector2] = []     # normale de chaque tronçon (rayon, hauteur)
	for i in k - 1: nor.append(Vector2(float(profil[i + 1][0]) - float(profil[i][0]), float(profil[i][1]) - float(profil[i + 1][1])).normalized())
	var st := SurfaceTool.new(); st.begin(Mesh.PRIMITIVE_TRIANGLES); var b := 0
	for i in k - 1:
		if absf(profil[i][0] - profil[i + 1][0]) + absf(profil[i][1] - profil[i + 1][1]) < 1e-6: continue
		for c in 2:
			var v := nor[i]; var w := i - 1 if c == 0 else i + 1
			if w >= 0 and w < nor.size() and nor[w].dot(v) > 0.72: v = (v + nor[w]).normalized()
			for a in n + 1:
				var t := TAU * a / n; st.set_normal(Vector3(cos(t) * v.x, v.y, sin(t) * v.x)); st.set_uv(Vector2(1.0 - float(a) / n, bande.y if c == 0 else bande.x)); st.add_vertex(Vector3(cos(t) * float(profil[i + c][1]), profil[i + c][0], sin(t) * float(profil[i + c][1])))
		for a in n: for q: int in [0, 1, n + 1, 1, n + 2, n + 1]: st.add_index(b + a + q)
		b += (n + 1) * 2
	st.generate_tangents(); return st.commit()

static func _piece(r: Node3D, m: Mesh, mat: String, p := Vector3.ZERO, rot := Vector3.ZERO) -> MeshInstance3D:
	var i := MeshInstance3D.new(); i.mesh = m; i.material_override = _matiere(mat); i.position = p; i.rotation_degrees = rot + (Vector3(0, 30, 0) if mat == "etiquette" else Vector3.ZERO); r.add_child(i); return i

static func _pave(t: Vector3) -> BoxMesh: var b := BoxMesh.new(); b.size = t; return b

## Étoffe pliée : pavé aux bords ronds, légèrement bosselé.
static func _pli(t: Vector3, graine: int) -> ArrayMesh:
	var s := SphereMesh.new(); s.radial_segments = 48; s.rings = 24; var a := s.get_mesh_arrays(); var v: PackedVector3Array = a[Mesh.ARRAY_VERTEX]; var h := t * 0.5; var g := FastNoiseLite.new(); g.seed = graine; g.frequency = 9.0
	for i in v.size():
		var d := v[i].normalized(); var q := Vector3(signf(d.x) * pow(absf(d.x), 0.22), signf(d.y) * pow(absf(d.y), 0.5), signf(d.z) * pow(absf(d.z), 0.22)); q /= maxf(1.0, maxf(absf(q.x), absf(q.z))); var p := q * h; p.y += g.get_noise_3d(p.x, graine, p.z) * 0.006 * absf(q.y); v[i] = p + Vector3(p.x, 0, p.z) * g.get_noise_2d(p.y * 3.0, p.x + p.z) * 0.08
	a[Mesh.ARRAY_VERTEX] = v; var m := ArrayMesh.new(); m.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, a); var st := SurfaceTool.new(); st.create_from(m, 0); st.generate_normals(); st.generate_tangents(); return st.commit()

static func _balle(r: Node3D, p: Vector3, l: float, rayon: float, rot := Vector3.ZERO) -> void:
	_piece(r, tour([[0, 0], [0, rayon], [l * 0.05, rayon], [l * 0.07, rayon * 0.86], [l * 0.1, rayon * 0.97], [l * 0.66, rayon * 0.95]], 18), "laiton", p, rot)
	var b := _piece(r, tour([[l * 0.66, rayon * 0.9], [l * 0.78, rayon * 0.86], [l * 0.89, rayon * 0.66], [l * 0.97, rayon * 0.3], [l, 0]], 18), "cuivre", p, rot); b.name = "Ogive%d" % r.get_child_count()

const BOUTEILLE := [[0.006, 0.0], [0.0, 0.029], [0.004, 0.033], [0.128, 0.033], [0.142, 0.030], [0.153, 0.0215], [0.162, 0.0155], [0.172, 0.0138], [0.200, 0.0135]]

## Modèle 3D d'un objet, tourné vers +Z.
static func modele(id: String) -> Node3D:
	var r := Node3D.new(); r.name = id; var f := fiche(id); var ch := "res://import/%s/%s.gltf" % [f.get("modele", ""), f.get("modele", "")]
	if f.get("modele", "") != "" and ResourceLoader.exists(ch): r.add_child((load(ch) as PackedScene).instantiate()); return r
	match id:
		"bandage", "bandage_propre":
			var g := "gaze" if id == "bandage" else "gaze_propre"
			var s := _piece(r, rouleau(0.026), g, Vector3(0, 0.026, 0), Vector3(90, 0, 0)); s.name = "Rouleau"
			_piece(r, _pave(Vector3(0.06, 0.0012, 0.052)), g, Vector3(0.028, 0.0008, 0))
			if id == "bandage_propre": _piece(r, tour([[-0.014, 0.0265], [0.014, 0.0265]], 32), "papier", Vector3(0, 0.026, 0), Vector3(90, 0, 0)); var s2 := _piece(r, rouleau(0.022), g, Vector3(-0.052, 0.022, -0.018), Vector3(90, 32, 0)); s2.name = "Rouleau2"
		"tissu":
			for i in 3: _piece(r, _pli(Vector3(0.15 - i * 0.008, 0.019, 0.11 - i * 0.006), i + 2), "tissu" if i != 1 else "tissu2", Vector3(0.003 * i, 0.011 + 0.017 * i, -0.002 * i), Vector3(0, 7.0 * i - 6.0, 0))
		"alcool":
			_piece(r, tour([[0.004, 0.0], [0.004, 0.030], [0.100, 0.030], [0.100, 0.0]]), "alcool"); _piece(r, tour(BOUTEILLE), "verre"); _piece(r, tour([[0.030, 0.0334], [0.104, 0.0334]], 36, Vector2(0.0, 0.25)), "etiquette", Vector3.ZERO, Vector3(0, 0, 0))
			_piece(r, tour([[0.184, 0.0158], [0.206, 0.0158], [0.208, 0.0145], [0.208, 0.0]]), "bouchon_noir")
		"cocktail":
			_piece(r, tour([[0.004, 0.0], [0.004, 0.030], [0.112, 0.030], [0.112, 0.0]]), "alcool"); _piece(r, tour(BOUTEILLE), "verre_brun")
			_piece(r, tour([[0.186, 0.0146], [0.190, 0.0165], [0.199, 0.0160], [0.204, 0.0125], [0.214, 0.0105], [0.226, 0.0115], [0.238, 0.0085], [0.246, 0.0]], 14), "gaze"); _piece(r, _pli(Vector3(0.020, 0.052, 0.007), 5), "gaze", Vector3(0.0145, 0.196, 0.003), Vector3(0, 0, 14)); _piece(r, _pli(Vector3(0.016, 0.040, 0.006), 9), "gaze", Vector3(-0.009, 0.202, 0.011), Vector3(-14, 30, -8))
		"conserve":
			_piece(r, tour([[0.003, 0.0], [0.003, 0.0345], [0.0, 0.0365], [0.002, 0.038], [0.005, 0.0365], [0.101, 0.0365], [0.104, 0.038], [0.106, 0.0365], [0.102, 0.0345], [0.102, 0.022], [0.101, 0.021], [0.101, 0.0]], 40), "fer_blanc")
			_piece(r, tour([[0.008, 0.0370], [0.098, 0.0370]], 40, Vector2(0.25, 0.5)), "etiquette")
		"eau":
			var p: Array = [[0.005, 0.0], [0.0, 0.024], [0.006, 0.031]]
			for i in 4: p.append_array([[0.014 + i * 0.011, 0.0315], [0.0195 + i * 0.011, 0.0295]])
			p.append_array([[0.060, 0.0315], [0.118, 0.0315], [0.128, 0.0300], [0.140, 0.0315], [0.156, 0.027], [0.172, 0.0165], [0.178, 0.0125], [0.190, 0.0125]])
			_piece(r, tour(p), "eau"); _piece(r, tour([[0.064, 0.0319], [0.114, 0.0319]], 36, Vector2(0.5, 0.75)), "etiquette"); _piece(r, tour([[0.184, 0.0148], [0.199, 0.0148], [0.200, 0.0138], [0.200, 0.0]]), "bouchon")
		"ferraille":
			_piece(r, _pave(Vector3(0.13, 0.003, 0.085)), "tole", Vector3(0, 0.004, 0), Vector3(2, 12, 0)); _piece(r, _pave(Vector3(0.085, 0.003, 0.060)), "tole", Vector3(-0.018, 0.019, -0.012), Vector3(-9, -28, 12)); _piece(r, _pave(Vector3(0.003, 0.034, 0.060)), "tole", Vector3(-0.056, 0.026, 0.004), Vector3(-9, -28, 14))
			_piece(r, tour([[-0.055, 0.0068], [-0.055, 0.0092], [0.055, 0.0092], [0.055, 0.0068], [-0.055, 0.0068]], 18), "rouille", Vector3(0.020, 0.031, 0.008), Vector3(0, 24, 82))
			for q: Array in [[Vector3(0.050, 0.010, 0.036), 20.0], [Vector3(0.012, 0.012, 0.048), -50.0]]: _piece(r, tour([[-0.022, 0.0], [-0.022, 0.0042], [0.010, 0.0042]], 12), "acier", q[0], Vector3(90, q[1], 0)); _piece(r, tour([[0.010, 0.0], [0.010, 0.0085], [0.016, 0.0085], [0.016, 0.0]], 6), "acier", q[0], Vector3(90, q[1], 0))
		"poudre":
			_piece(r, tour([[0.0, 0.0], [0.0, 0.040], [0.066, 0.040], [0.068, 0.039], [0.068, 0.0]], 40), "bouchon_noir"); _piece(r, tour([[0.004, 0.0404], [0.062, 0.0404]], 40, Vector2(0.75, 1.0)), "etiquette"); _piece(r, tour([[0.064, 0.0415], [0.082, 0.0415], [0.084, 0.0400], [0.084, 0.0]], 40), "acier")
		"cartouches_pistolet":
			for i in 5: _balle(r, Vector3(-0.022 + 0.0112 * i, 0.0, -0.006 + 0.004 * (i % 2)), 0.029, 0.0050)
			_balle(r, Vector3(0.016, 0.005, 0.014), 0.029, 0.0050, Vector3(0, 20, 90)); _balle(r, Vector3(-0.002, 0.005, 0.020), 0.029, 0.0050, Vector3(0, -14, 90))
		"cartouches_fusil_pompe":
			for q: Array in [[Vector3(-0.022, 0, -0.008), Vector3.ZERO], [Vector3(0.002, 0, -0.012), Vector3.ZERO], [Vector3(0.026, 0, -0.006), Vector3.ZERO], [Vector3(0.036, 0.0113, 0.022), Vector3(0, 12, 90)]]:
				_piece(r, tour([[0.0, 0.0], [0.0, 0.0113], [0.0015, 0.0113], [0.002, 0.0103], [0.016, 0.0103]], 20), "laiton", q[0], q[1]); _piece(r, tour([[0.016, 0.0101], [0.066, 0.0101], [0.0685, 0.0085], [0.0675, 0.0]], 20), "cartouche", q[0], q[1])
		_: _piece(r, _pave(Vector3.ONE * 0.08), "papier", Vector3(0, 0.04, 0))
	return r

## Rouleau de gaze couché sur l'axe Y, tranche en spirale.
static func rouleau(rayon: float, l := 0.052) -> ArrayMesh:
	var p: Array = [[-l * 0.5 + 0.001, 0.0], [-l * 0.5 + 0.001, rayon * 0.28]]
	for i in 7: var a := rayon * (0.30 + 0.1 * i); p.append_array([[-l * 0.5, a], [-l * 0.5 + 0.0012, a + rayon * 0.055]])
	p.append_array([[-l * 0.5 + 0.0005, rayon], [l * 0.5 - 0.0005, rayon]])
	for i in range(6, -1, -1): var a := rayon * (0.30 + 0.1 * i); p.append_array([[l * 0.5 - 0.0012, a + rayon * 0.055], [l * 0.5, a]])
	p.append([l * 0.5 - 0.001, 0.0]); return tour(p, 32)
