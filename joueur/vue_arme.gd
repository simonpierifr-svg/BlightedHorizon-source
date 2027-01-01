class_name VueArme
extends Node3D
## Bras et arme vus par le joueur. Repère = caméra (‑Z devant). Tout est procédural : l'arme est placée,
## puis chaque main vient la saisir (IK à deux os, doigts posés d'après PrisesMain).

const FOV_ARME := 50.0      ## champ propre à l'arme, indépendant du champ de la caméra
const PROFONDEUR := 0.28    ## profondeur comprimée : l'arme ne traverse jamais un mur
const L_BRAS := 0.346903
const L_AVANT := 0.246288
const PLI_MAX_G := 1.05
const PLI_MAX_D := 1.35
const SON_CHARGEUR := "Weapons/Reload"

class Ressort:
	var x := Vector3.ZERO
	var v := Vector3.ZERO
	var k: float
	var c: float
	func _init(raideur: float, amorti: float) -> void: k = raideur; c = amorti
	func maj(dt: float, but := Vector3.ZERO) -> void:
		var n := maxi(1, ceili(dt / 0.008)); var h := dt / n
		for i in n: v += ((but - x) * k - v * c) * h; x += v * h

signal evenement(nom: String)   ## "son:…", "ejecter_chargeur", "ejecter_cartouches", "charge", "fini", "coup", "soin_fini", "cocktail_allume", "cocktail_lache"

var fiches: Array[Dictionary] = ArmesJoueur.fiches()
var actuelle := 0
var visee := 0.0
var masquee := false

var _bras: Node3D
var _sk: Skeleton3D
var _base: Transform3D            # squelette -> caméra
var _tronc: Transform3D           # os parent des bras -> caméra
var _os: Dictionary = {}
var _armes: Array[Node3D] = []
var _pieces: Array[Dictionary] = []
var _lampes: Array[Node3D] = []
var _mats: Array[BaseMaterial3D] = []
var _eclair: Array[MeshInstance3D] = []
var _eclair_mat: StandardMaterial3D
var _t_eclair := 0.0
var _chargeur_pist: MeshInstance3D
var _cartouches: Node3D
var maille_douille: Mesh
var maille_cartouche: Mesh

# état d'animation
var _repos := Transform3D.IDENTITY
var _vise := Transform3D.IDENTITY
var transfo_arme := Transform3D.IDENTITY
var _r_pos := Ressort.new(260.0, 22.0)      # recul
var _r_rot := Ressort.new(240.0, 19.0)
var _r_regard := Ressort.new(90.0, 15.0)    # inertie du regard
var _r_choc := Ressort.new(160.0, 15.0)     # atterrissage, enclenchements
var _course := 0.0
var _mur := 0.0
var _nage := 0.0
var _temps := 0.0
var _manip := 0.0                            # 1 pendant un rechargement : le coude gauche s'écarte

var _t_levier := 0.0
var _culasse_ouverte := false
var _detente := 0.0
var _t_equipe := -1.0
var _suivante := -1
var _t_recharge := -1.0
var _recharge_vide := false
var _marques: Dictionary = {}
var _t_coup := -1.0
var _tr_piece: Dictionary = {}              # repère des pièces mobiles, dans le repère de l'arme
var canon_leve := 0

# mains occupées à autre chose que l'arme : "soin" ou "cocktail"
const DUREE_SOIN := 2.5
var mode := ""
var abaisse := 0.0                           ## arme un peu baissée (sac ouvert)
var bande_posee := false                     ## le bandage reste visible sur l'avant-bras gauche
var _range := 0.0
var _t_mode := 0.0
var _t_sortie := -1.0
var _t_jet := -1.0
var _bande_avant := false
var _av: Dictionary = {}                     # avant-bras : repère de l'os, par côté
var _rouleau: Node3D
var _bande: MeshInstance3D
var _ruban: MeshInstance3D
var _bande_p := PackedVector3Array()
var _bande_n := PackedVector3Array()
var _bande_u := PackedVector2Array()
var _gaze: BaseMaterial3D
var _bouteille: Node3D
var _flamme: GPUParticles3D

func _ready() -> void:
	physics_interpolation_mode = Node.PHYSICS_INTERPOLATION_MODE_OFF
	_monter_bras(); _monter_armes(); _monter_eclair(); _monter_soin(); _montrer(actuelle)

# ---------------------------------------------------------------- montage

func _regle(m: BaseMaterial3D) -> BaseMaterial3D:
	m.use_z_clip_scale = true; m.z_clip_scale = PROFONDEUR; m.use_fov_override = true; m.fov_override = FOV_ARME; m.metallic_specular = minf(m.metallic_specular, 0.32); m.disable_fog = true; _mats.append(m); return m

func _maillage(mi: MeshInstance3D) -> void:
	mi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF; mi.extra_cull_margin = 4.0; mi.layers = 2; mi.gi_mode = GeometryInstance3D.GI_MODE_DYNAMIC; mi.lod_bias = 8.0

func _monter_bras() -> void:
	_bras = (load("res://import/Bras/Bras.gltf") as PackedScene).instantiate(); add_child(_bras)
	for a in _bras.find_children("*", "AnimationPlayer", true, false): a.get_parent().remove_child(a); a.free()
	_sk = _bras.find_children("*", "Skeleton3D", true, false)[0]
	_base = Transform3D.IDENTITY; var n: Node3D = _sk
	while n != self: _base = n.transform * _base; n = n.get_parent() as Node3D
	for i in _sk.get_bone_count():
		var nom := _sk.get_bone_name(i)
		if nom.contains("_end"): continue
		for c: String in ["R", "L"]:
			var k := nom.find("." + c); if k > 0: _os[nom.substr(0, k) + ("_d" if c == "R" else "_g")] = i
	_tronc = _base * _sk.get_bone_global_rest(_sk.get_bone_parent(_os["Arm_1_d"]))
	var peau := _dup("res://import/Bras/Bras.gltf", "bras"); var gant := _dup("res://import/Bras/Bras.gltf", "gant")
	peau.subsurf_scatter_enabled = true; peau.subsurf_scatter_strength = 0.18; peau.subsurf_scatter_skin_mode = true
	var manche := _tissu("manche"); var montre := _tissu("montre")
	for m: MeshInstance3D in _bras.find_children("*", "MeshInstance3D", true, false):
		_maillage(m)
		var main := m.name.contains("8")
		m.set_surface_override_material(0, gant if main else manche); m.set_surface_override_material(1, peau if main else montre)

func _dup(scene: String, nom: String) -> BaseMaterial3D:
	var s: Node = (load(scene) as PackedScene).instantiate(); var r: BaseMaterial3D
	for m: MeshInstance3D in s.find_children("*", "MeshInstance3D", true, false):
		for i in m.mesh.get_surface_count():
			var x := m.mesh.surface_get_material(i) as BaseMaterial3D
			if x and x.resource_name == nom: r = x.duplicate()
	s.free(); return _regle(r)

func _tissu(nom: String) -> BaseMaterial3D:
	var m := StandardMaterial3D.new(); var t := "res://joueur/textures/%s_" % nom
	m.albedo_texture = load(t + "base.jpg"); m.normal_enabled = true; m.normal_texture = load(t + "normal.png")
	var orm: Texture2D = load(t + "orm.jpg"); m.roughness_texture = orm; m.roughness_texture_channel = BaseMaterial3D.TEXTURE_CHANNEL_GREEN; m.metallic_texture = orm; m.metallic_texture_channel = BaseMaterial3D.TEXTURE_CHANNEL_BLUE; m.metallic = 1.0
	m.ao_enabled = true; m.ao_texture = orm; m.ao_texture_channel = BaseMaterial3D.TEXTURE_CHANNEL_RED; m.cull_mode = BaseMaterial3D.CULL_DISABLED
	return _regle(m)

func _metal(c: Color, rug: float, metal := 1.0) -> BaseMaterial3D:
	var m := StandardMaterial3D.new(); m.albedo_color = c; m.roughness = rug; m.metallic = metal; return m

func _monter_armes() -> void:
	var laiton := _metal(Color(0.72, 0.52, 0.24), 0.32); var rouge := _metal(Color(0.42, 0.045, 0.035), 0.5, 0.0)
	maille_douille = _tour([[0.0, 0.0], [0.0, 0.0057], [0.0015, 0.0057], [0.003, 0.0048], [0.004, 0.0057], [0.030, 0.0052], [0.033, 0.0043], [0.039, 0.0043], [0.039, 0.0]], 12, laiton)
	var cart := ArrayMesh.new()
	_tour([[-0.035, 0.0], [-0.035, 0.0113], [-0.0335, 0.0113], [-0.0335, 0.0103], [-0.019, 0.0103]], 18, laiton, cart); _tour([[-0.019, 0.0101], [0.033, 0.0101], [0.0345, 0.0085], [0.0335, 0.0]], 18, rouge, cart)
	maille_cartouche = cart
	for i in fiches.size():
		var f := fiches[i]; var r := Node3D.new(); r.name = f.nom; add_child(r); _armes.append(r); var ps: Dictionary = {}
		for p: String in f.pieces:
			var mi := MeshInstance3D.new(); mi.name = p; mi.mesh = load("res://joueur/modeles/%s_%s.res" % [f.nom, p]); _maillage(mi); r.add_child(mi); ps[p] = mi
			for s in mi.mesh.get_surface_count():
				var m := (mi.mesh.surface_get_material(s) as BaseMaterial3D).duplicate() as BaseMaterial3D
				if m.resource_name == "garde": m.albedo_color = Color(0.58, 0.55, 0.52); m.metallic_specular = 0.2   # bois trop clair en plein soleil
				if f.nom == "pistolet": m.albedo_color = Color(0.80, 0.81, 0.84)
				mi.set_surface_override_material(s, _regle(m))
		_pieces.append(ps)
		var l := _creer_lampe(); l.transform = f.lampe; r.add_child(l); _lampes.append(l)
		if (f.lampe_fixe as Vector3).length() > 0.001:
			var e := MeshInstance3D.new(); var b := BoxMesh.new(); b.size = Vector3(0.012, 0.012, 0.030); b.material = _regle(_metal(Color(0.03, 0.03, 0.032), 0.55, 0.6)); e.mesh = b; e.position = (f.lampe_fixe as Vector3) * 0.72; _maillage(e); l.add_child(e)
	# chargeur du pistolet (caché dans la poignée, visible pendant le rechargement)
	_chargeur_pist = MeshInstance3D.new(); var acier := _regle(_metal(Color(0.10, 0.10, 0.105), 0.38)); var am := ArrayMesh.new()
	_boite(am, Vector3(0.0160, 0.098, 0.0270), Vector3.ZERO, acier); _boite(am, Vector3(0.0200, 0.006, 0.0335), Vector3(0, -0.050, 0), acier); _boite(am, Vector3(0.0085, 0.009, 0.020), Vector3(0, 0.052, -0.002), _regle(_metal(Color(0.72, 0.52, 0.24), 0.3)))
	_chargeur_pist.mesh = am; _maillage(_chargeur_pist); _armes[1].add_child(_chargeur_pist)
	_chargeur_pist.set_meta("base", Transform3D(Basis(Vector3.RIGHT, atan2(-0.155, 0.988)), Vector3(0, -0.018, 0.0665)))
	# deux cartouches + fond des chambres du fusil de chasse
	_cartouches = Node3D.new(); _armes[2].add_child(_cartouches)
	for y: float in [0.0124, -0.0124]:
		var c := MeshInstance3D.new(); c.mesh = cart; c.position.y = y; c.scale = Vector3.ONE * 0.87; _maillage(c); _cartouches.add_child(c)
		for s in 2: c.set_surface_override_material(s, _regle((cart.surface_get_material(s) as BaseMaterial3D).duplicate() as BaseMaterial3D))
	_cartouches.visible = false
	var noir := _regle(_metal(Color(0.012, 0.012, 0.012), 0.8, 0.0))
	var fond := MeshInstance3D.new(); var fm := ArrayMesh.new()
	for y: float in [0.0858, 0.0598]: _tour([[-0.0290, 0.0], [-0.0290, 0.0094], [-0.0260, 0.0094]], 20, noir, fm, Vector3(0, y, 0))
	fond.mesh = fm; _maillage(fond); (_pieces[2]["canons"] as Node3D).add_child(fond)

func _boite(am: ArrayMesh, t: Vector3, c: Vector3, m: Material) -> void:
	var b := BoxMesh.new(); b.size = t; var st := SurfaceTool.new(); st.append_from(b, 0, Transform3D(Basis.IDENTITY, c)); st.commit(am); am.surface_set_material(am.get_surface_count() - 1, m)

## Solide de révolution autour de -Z : profil [[longueur, rayon], …].
func _tour(profil: Array, n: int, m: Material, am: ArrayMesh = null, c := Vector3.ZERO) -> ArrayMesh:
	if am == null: am = ArrayMesh.new()
	var st := SurfaceTool.new(); st.begin(Mesh.PRIMITIVE_TRIANGLES)
	for i in profil.size() - 1:
		for k in n:
			var pt := func(j: int, q: int) -> Vector3: var a := TAU * q / n; return c + Vector3(cos(a) * profil[j][1], sin(a) * profil[j][1], -profil[j][0])
			var a0: Vector3 = pt.call(i, k); var b0: Vector3 = pt.call(i, k + 1); var a1: Vector3 = pt.call(i + 1, k); var b1: Vector3 = pt.call(i + 1, k + 1)
			st.set_smooth_group(-1)
			for t: Array in [[a0, b0, a1], [b0, b1, a1]]:
				if (t[1] - t[0]).cross(t[2] - t[0]).length() < 1e-10: continue
				for p: Vector3 in t: st.set_uv(Vector2(float(k) / n, float(i) / profil.size())); st.add_vertex(p)
	st.generate_normals(); st.commit(am); am.surface_set_material(am.get_surface_count() - 1, m); return am

func _creer_lampe() -> Node3D:
	var r := Node3D.new(); var mi := MeshInstance3D.new(); var am := ArrayMesh.new(); var noir := _regle(_metal(Color(0.060, 0.062, 0.066), 0.40, 0.25))
	_tour([[-0.085, 0.0], [-0.085, 0.0125], [-0.083, 0.0145], [-0.060, 0.0145], [-0.059, 0.0135], [-0.056, 0.0135], [-0.055, 0.0145], [0.032, 0.0145], [0.034, 0.0138], [0.037, 0.0138], [0.050, 0.0205], [0.056, 0.0205], [0.057, 0.0195], [0.060, 0.0195], [0.061, 0.0212], [0.078, 0.0212], [0.078, 0.0185], [0.072, 0.0178]], 24, noir, am)
	var verre := _regle(_metal(Color(0.55, 0.57, 0.6), 0.12, 0.2)); verre.emission_enabled = true; verre.emission = Color(1.0, 0.95, 0.85); verre.emission_energy_multiplier = 0.0; verre.resource_name = "verre"
	_tour([[0.072, 0.0178], [0.0725, 0.0]], 24, verre, am); mi.mesh = am; _maillage(mi); r.add_child(mi); r.set_meta("verre", verre); return r

func _monter_eclair() -> void:
	_eclair_mat = StandardMaterial3D.new(); _eclair_mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED; _eclair_mat.blend_mode = BaseMaterial3D.BLEND_MODE_ADD; _eclair_mat.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA; _eclair_mat.albedo_texture = load("res://joueur/textures/eclair.png"); _eclair_mat.cull_mode = BaseMaterial3D.CULL_DISABLED
	_eclair_mat.albedo_color = Color(3.6, 3.2, 2.5); _eclair_mat.uv1_scale = Vector3(0.5, 0.5, 1); _regle(_eclair_mat)
	for i in 3:
		var m := MeshInstance3D.new(); var q := QuadMesh.new(); q.material = _eclair_mat; m.mesh = q; _maillage(m); m.visible = false; add_child(m); _eclair.append(m)

## Rouleau, bande enroulée et bouteille tenus par les mains.
func _monter_soin() -> void:
	_rouleau = Node3D.new(); add_child(_rouleau); _rouleau.visible = false; var g := MeshInstance3D.new(); g.mesh = ObjetsJoueur.rouleau(0.022); g.rotation_degrees.x = 90.0; _rouleau.add_child(g); _maillage(g)
	_gaze = _regle(ObjetsJoueur._matiere("gaze").duplicate() as BaseMaterial3D); g.material_override = _gaze
	_bande = MeshInstance3D.new(); _bande.visible = false; add_child(_bande); _maillage(_bande); _bande.material_override = _gaze
	_ruban = MeshInstance3D.new(); _ruban.visible = false; add_child(_ruban); _maillage(_ruban); _ruban.material_override = _gaze
	for i in SEG_BANDE + 1:
		var u := float(i) / SEG_BANDE; var a := _angle_bande(u); var ce := 0.113 + 0.032 * (0.5 - 0.5 * cos(u * PI * 3.0)); var ep := 0.0022 + 0.0008 * u * TOURS_BANDE
		for k in 4:
			var y := ce + (k / 3.0 - 0.5) * 0.030 + 0.0016 * sin(a * 3.0 + k); var e := _section(y); var ro := ep - (0.0009 if k == 0 or k == 3 else 0.0)
			_bande_p.append(Vector3(e.x + cos(a) * (e.y + ro), y, e.z + sin(a) * (e.w + ro))); _bande_n.append(Vector3(cos(a), 0.12 * (k - 1.5), sin(a)).normalized()); _bande_u.append(Vector2(u * 9.0, k / 3.0 * 0.35))
	_bouteille = Node3D.new(); _bouteille.visible = false; add_child(_bouteille); var b := ObjetsJoueur.modele("cocktail"); b.position.y = -0.085; _bouteille.add_child(b)
	for m: MeshInstance3D in b.find_children("*", "MeshInstance3D", true, false): _maillage(m); m.material_override = _regle((m.material_override as BaseMaterial3D).duplicate() as BaseMaterial3D)
	_flamme = FeuAuSol.flammes(12, 0.42, 0.125); _flamme.local_coords = true; _flamme.layers = 2; _flamme.extra_cull_margin = 4.0; _flamme.emitting = false; _flamme.position.y = 0.137; var fm := (_flamme.draw_pass_1 as QuadMesh).material as StandardMaterial3D; fm.proximity_fade_enabled = false; _regle(fm); _bouteille.add_child(_flamme)

const SEG_BANDE := 132
const TOURS_BANDE := 4.0
static func _angle_bande(u: float) -> float: return -4.1 - u * TOURS_BANDE * TAU

## Coupe de l'avant-bras gauche (manche puis peau) à la distance y du coude : centre x, demi-largeur, centre z, demi-épaisseur.
static func _section(y: float) -> Vector4:
	const S := [[0.090, -0.002, 0.0515, 0.000, 0.0480], [0.105, -0.003, 0.0500, 0.000, 0.0475], [0.120, -0.002, 0.0440, 0.000, 0.0435], [0.135, -0.003, 0.0390, -0.001, 0.0395], [0.147, 0.000, 0.0330, 0.002, 0.0325], [0.162, 0.000, 0.0285, 0.002, 0.0285]]
	for i in range(1, S.size()):
		if y <= S[i][0] or i == S.size() - 1: var k := clampf((y - S[i - 1][0]) / (S[i][0] - S[i - 1][0]), 0.0, 1.0); return Vector4(lerpf(S[i - 1][1], S[i][1], k), lerpf(S[i - 1][2], S[i][2], k), lerpf(S[i - 1][3], S[i][3], k), lerpf(S[i - 1][4], S[i][4], k))
	return Vector4(0, 0.04, 0, 0.04)

func _montrer_bande(u: float) -> void:
	var n := int(u * SEG_BANDE); _bande.visible = n > 0
	if n < 1 or _bande.get_meta("n", -1) == n: return
	_bande.set_meta("n", n); var ix := PackedInt32Array()
	for i in n: for k in 3: var a := i * 4 + k; ix.append_array([a, a + 1, a + 4, a + 1, a + 5, a + 4])
	var t: Array = []; t.resize(Mesh.ARRAY_MAX); t[Mesh.ARRAY_VERTEX] = _bande_p; t[Mesh.ARRAY_NORMAL] = _bande_n; t[Mesh.ARRAY_TEX_UV] = _bande_u; t[Mesh.ARRAY_INDEX] = ix; var tg := PackedFloat32Array(); tg.resize(_bande_p.size() * 4)
	for i in _bande_p.size(): var q := Vector3(_bande_n[i].z, 0, -_bande_n[i].x).normalized(); tg[i * 4] = q.x; tg[i * 4 + 1] = q.y; tg[i * 4 + 2] = q.z; tg[i * 4 + 3] = 1.0
	t[Mesh.ARRAY_TANGENT] = tg; var m := ArrayMesh.new(); m.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, t); _bande.mesh = m

# ---------------------------------------------------------------- commandes

## Pose un bandage : 2,5 s, puis evenement("soin_fini").
func soigner(propre: bool) -> void:
	mode = "soin"; _t_mode = 0.0; _t_sortie = -1.0; _marques.clear(); _bande_avant = bande_posee; bande_posee = false; _gaze.albedo_color = Color(0.86, 0.86, 0.83) if propre else Color(0.70, 0.665, 0.57)

func prendre_cocktail() -> void: mode = "cocktail"; _t_mode = 0.0; _t_sortie = -1.0; _t_jet = -1.0; _marques.clear(); _flamme.emitting = false
func pret_a_lancer() -> bool: return mode == "cocktail" and _t_mode > 0.75 and _t_jet < 0.0 and _t_sortie < 0.0
func lancer_cocktail() -> void: _t_jet = 0.0
func jet_en_cours() -> bool: return _t_jet >= 0.0

## Lâche ce que tiennent les mains et reprend l'arme ; sec = sans animation (mort, chargement).
func liberer_mains(sec := false) -> void:
	if mode == "": return
	if mode == "soin": bande_posee = _bande_avant
	if sec: mode = ""; _t_jet = -1.0; _rouleau.visible = false; _ruban.visible = false; _bouteille.visible = false; _flamme.emitting = false
	elif _t_sortie < 0.0: _t_sortie = 0.0

## Montre tout de suite un objet, sans animation (partie restaurée).
func poser(i: int, vide: bool) -> void:
	liberer_mains(true); _t_equipe = -1.0; _t_recharge = -1.0; _t_coup = -1.0; _cartouches.visible = false; _montrer(i); _culasse_ouverte = vide and fiches[i].nom == "pistolet"; set_meta("vide", vide)

func fiche() -> Dictionary: return fiches[actuelle]
func occupee() -> bool: return mode != "" or _range > 0.35 or _t_equipe >= 0.0 or _t_recharge >= 0.0 or _t_coup >= 0.0
func recharge_en_cours() -> bool: return _t_recharge >= 0.0
func change_en_cours() -> bool: return _t_equipe >= 0.0

func _montrer(i: int) -> void:
	for k in _armes.size(): _armes[k].visible = k == i
	actuelle = i; var f := fiches[i]
	_repos = Transform3D(Basis.from_euler(_rad(f.repos[1])), f.repos[0])
	var a: Vector3 = f.mire_arriere; var d: Vector3 = (f.mire_avant - a).normalized(); var b := Basis.looking_at(d, Vector3.UP).inverse()
	_vise = Transform3D(b, Vector3(0, 0, -f.oeil) - b * a); _marques.clear(); _culasse_ouverte = false

func equiper(i: int, vide: bool) -> void:
	if i == actuelle and _t_equipe < 0.0: return
	_t_recharge = -1.0; _t_coup = -1.0
	if _t_equipe < 0.0: _t_equipe = 0.0
	elif _t_equipe >= 0.24: _t_equipe = 0.0
	_suivante = i; set_meta("vide", vide)

func recharger(vide: bool) -> void:
	_t_recharge = 0.0; _recharge_vide = vide; _marques.clear()

func annuler_recharge() -> void:
	_t_recharge = -1.0; _cartouches.visible = false

func coup_de_crosse() -> void:
	_t_coup = 0.0; _marques.clear()

func culasse_ouverte(o: bool) -> void: _culasse_ouverte = o
func presser(v: float) -> void: _detente = v

func tir(v: float) -> void:
	var f := fiche(); var k := lerpf(1.0, 0.55, v); var r: Vector3 = f.recul; var q: Vector3 = f.recul_rot
	_r_pos.v += Vector3(randf_range(-0.004, 0.004) * 12.0, r.y * 16.0 * k, r.z * 24.0 * lerpf(1.0, 0.8, v))
	_r_rot.v += Vector3(q.x * 24.0 * k, randf_range(-q.y, q.y) * 22.0 * k, randf_range(-q.z, q.z) * 20.0)
	_t_levier = 1.0; _t_eclair = 0.05
	var b: Vector3 = f.bouche[canon_leve % (f.bouche as Array).size()]; var t: float = f.flash * randf_range(0.8, 1.2)
	var c := Vector2(randi() % 2, randi() % 2) * 0.5; _eclair_mat.uv1_offset = Vector3(c.x, c.y, 0); var ang := randf() * TAU
	for i in 3:
		var e := _eclair[i]; e.visible = true
		var o := Basis(Vector3.BACK, ang) if i == 0 else Basis(Vector3.BACK, ang + PI * 0.5 * i) * Basis(Vector3.UP, PI * 0.5)
		e.set_meta("tr", Transform3D(o.scaled(Vector3.ONE * (t if i == 0 else t * 1.15)), b + Vector3(0, 0, -0.01 if i == 0 else -t * 0.35)))

func choc(v: Vector3) -> void: _r_choc.v += v

func allumer(on: bool) -> void:
	for l in _lampes: (l.get_meta("verre") as BaseMaterial3D).emission_energy_multiplier = 14.0 if on else 0.0

func montrer_lampe_fixee(on: bool) -> void:
	for i in 3: _lampes[i].visible = on

## Place un point de l'arme dans le monde, corrigé de la différence de champ entre l'arme et la caméra.
func vers_monde(p: Vector3, cam: Camera3D) -> Vector3:
	var q := transfo_arme * p; var k := tan(deg_to_rad(cam.fov * 0.5)) / tan(deg_to_rad(FOV_ARME * 0.5)); return cam.global_transform * Vector3(q.x * k, q.y * k, q.z)

func bouche() -> Vector3:
	var b: Array = fiche().bouche; return b[canon_leve % b.size()]

func lampe_avant() -> Vector3: return _lampes[actuelle].transform * Vector3(0, 0, -0.085)

# ---------------------------------------------------------------- animation

static func _rad(v: Vector3) -> Vector3: return Vector3(deg_to_rad(v.x), deg_to_rad(v.y), deg_to_rad(v.z))
static func _s(a: float, b: float, t: float) -> float: return smoothstep(a, b, t)

## Interpole des étapes [[instant, valeur], …] avec départs et arrivées doux.
static func _piste(t: float, e: Array) -> Variant:
	if t <= e[0][0]: return e[0][1]
	for i in range(1, e.size()):
		if t < e[i][0]: var k := smoothstep(0.0, 1.0, (t - e[i - 1][0]) / (e[i][0] - e[i - 1][0])); return lerp(e[i - 1][1], e[i][1], k)
	return e[-1][1]

func _marque(nom: String, t: float, quand: float) -> bool:
	if t >= quand and not _marques.has(nom): _marques[nom] = true; return true
	return false

## Mouvement de la prise : renvoie [transformation du poignet dans l'arme, 17 quaternions].
func _prise(nom: String, repere: Transform3D) -> Array:
	var p: Array = PrisesMain.PRISES[nom]; return [repere * (p[0] as Transform3D), p[1]]

static func _melange(a: Array, b: Array, w: float, arc := Vector3.ZERO) -> Array:
	if w <= 0.0: return a
	if w >= 1.0: return b
	var t := (a[0] as Transform3D).interpolate_with(b[0], w); t.origin += arc * sin(PI * w)
	var q: Array = []; q.resize(17)
	for i in 17: q[i] = (a[1][i] as Quaternion).slerp(b[1][i], w)
	return [t, q]

## Étapes d'une main [[instant, prise, repère, arc], …] : reste sur une étape jusqu'au départ vers la suivante (durée d).
func _suit(t: float, e: Array) -> Array:
	var r := _prise(e[0][1], e[0][2])
	for i in range(1, e.size()):
		var w := smoothstep(e[i][0] - e[i][3], e[i][0], t)
		if w <= 0.0: break
		var arc: Vector3 = e[i][4] if e[i].size() > 4 else Vector3.ZERO
		r = _melange(r, _prise(e[i][1], e[i][2]), w, arc)
	return r

func maj(dt: float, e: Dictionary) -> void:
	visible = not masquee
	if dt <= 0.0: return
	_temps += dt; var f := fiche(); var v := visee * visee * (3.0 - 2.0 * visee)
	# --- changement d'objet : baisse, échange, lève
	var baisse := 0.0
	if _t_equipe >= 0.0:
		var av := _t_equipe; _t_equipe += dt
		if av < 0.24 and _t_equipe >= 0.24:
			_montrer(_suivante); f = fiche(); _culasse_ouverte = get_meta("vide", false) and f.nom == "pistolet"; _r_pos.x = Vector3.ZERO; _r_rot.x = Vector3.ZERO; evenement.emit("son:sortie")
		baisse = _s(0.0, 0.24, _t_equipe) if _t_equipe < 0.24 else 1.0 - _s(0.24, 0.66, _t_equipe)
		if _t_equipe >= 0.66: _t_equipe = -1.0; evenement.emit("fini")
	_range = move_toward(_range, 1.0 if mode != "" else abaisse, dt * 4.0); baisse = maxf(baisse, smoothstep(0.0, 1.0, _range))
	# --- balancements
	_course = move_toward(_course, 1.0 if e.course and _t_recharge < 0.0 and _t_coup < 0.0 else 0.0, dt * 4.5); var co := smoothstep(0.0, 1.0, _course)
	_mur = lerpf(_mur, e.mur, 1.0 - exp(-dt * 14.0)); _nage = move_toward(_nage, 1.0 if e.nage else 0.0, dt * 3.0)
	var rg: Vector2 = e.regard; _r_regard.maj(dt, Vector3(clampf(rg.y, -5.0, 5.0), clampf(rg.x, -7.0, 7.0), clampf(rg.x, -7.0, 7.0)) * -0.62)
	_r_pos.maj(dt); _r_rot.maj(dt); _r_choc.maj(dt)
	var ph: float = e.phase * PI; var al: float = e.allure  # 0 immobile, 1 marche, 2 course
	var amp := al * lerpf(1.0, 0.16, v); var pas := Vector3(sin(ph) * 0.0065, -absf(sin(ph)) * 0.0075 + 0.004, 0.0) * amp; var pas_r := Vector3(absf(sin(ph)) * 0.35, sin(ph) * 0.55, sin(ph) * 0.7) * amp
	pas += Vector3(sin(ph) * 0.020, -absf(cos(ph)) * 0.014, sin(ph * 2.0) * 0.006) * co; pas_r += Vector3(cos(ph * 2.0) * 1.6, sin(ph) * 3.0, sin(ph) * 2.5) * co
	var res := lerpf(1.0, 0.22, v); pas += Vector3(sin(_temps * 0.9) * 0.0010, sin(_temps * 1.7) * 0.0018, 0) * res; pas_r += Vector3(sin(_temps * 1.7 + 0.6) * 0.22, sin(_temps * 0.8) * 0.22, sin(_temps * 0.6) * 0.3) * res
	var vit: Vector3 = e.vitesse; pas += Vector3(-vit.x * 0.0022, clampf(-vit.y * 0.004, -0.03, 0.03), vit.z * 0.0018) * lerpf(1.0, 0.25, v); pas_r.z += -vit.x * 0.55 * lerpf(1.0, 0.3, v)
	# --- rechargement, coup de crosse
	_tr_piece = {"arme": Transform3D.IDENTITY, "chargeur": Transform3D.IDENTITY, "levier": Transform3D.IDENTITY, "culasse": Transform3D.IDENTITY, "canons": Transform3D.IDENTITY, "cartouches": Transform3D.IDENTITY, "poche": Transform3D.IDENTITY}
	_t_levier = maxf(0.0, _t_levier - dt * 11.0); var rec := sin(minf(1.0, _t_levier) * PI)
	if f.nom == "fusil_assaut": _tr_piece.levier.origin.z = 0.075 * rec
	if f.nom == "pistolet": _tr_piece.culasse.origin.z = 0.030 if _culasse_ouverte else 0.032 * rec
	var md := _prise(f.prise_d, Transform3D.IDENTITY); var mg := _prise(f.prise_g, Transform3D.IDENTITY)
	var ap := Vector3.ZERO; var ar := Vector3.ZERO; var hors_visee := 0.0
	_chargeur_pist.visible = false
	if _t_recharge >= 0.0:
		_t_recharge += dt; var r: Array
		match f.nom:
			"fusil_assaut": r = _recharge_fusil(_t_recharge)
			"pistolet": r = _recharge_pistolet(_t_recharge)
			"fusil_pompe": r = _recharge_chasse(_t_recharge)
			_: r = [ap, ar, md, mg]
		ap = r[0]; ar = r[1]; md = r[2]; mg = r[3]
		var fin: float = f.recharge_vide if _recharge_vide else f.recharge
		hors_visee = _s(0.0, 0.2, _t_recharge) * (1.0 - _s(fin - 0.3, fin, _t_recharge))
		if _t_recharge >= fin: _t_recharge = -1.0; _cartouches.visible = false; evenement.emit("fini")
	if _t_coup >= 0.0:
		_t_coup += dt; var t := _t_coup; hors_visee = maxf(hors_visee, _s(0.0, 0.08, t) * (1.0 - _s(0.35, 0.6, t)))
		if f.nom == "lampe" or f.nom == "pistolet":
			ap += _piste(t, [[0.0, Vector3.ZERO], [0.13, Vector3(0.05, 0.09, 0.10)], [0.22, Vector3(-0.09, -0.01, -0.17)], [0.32, Vector3(-0.11, -0.05, -0.10)], [0.58, Vector3.ZERO]]); ar += _piste(t, [[0.0, Vector3.ZERO], [0.13, Vector3(38, -12, -14)], [0.22, Vector3(-28, 16, 14)], [0.32, Vector3(-30, 18, 12)], [0.58, Vector3.ZERO]])
		else:
			ap += _piste(t, [[0.0, Vector3.ZERO], [0.14, Vector3(0.05, 0.02, 0.10)], [0.24, Vector3(-0.10, 0.10, -0.20)], [0.34, Vector3(-0.12, 0.08, -0.14)], [0.6, Vector3.ZERO]]); ar += _piste(t, [[0.0, Vector3.ZERO], [0.14, Vector3(4, 22, -10)], [0.24, Vector3(14, 82, -22)], [0.34, Vector3(12, 86, -20)], [0.6, Vector3.ZERO]])
		if _marque("coup", t, 0.2): evenement.emit("coup")
		if t >= 0.6: _t_coup = -1.0; evenement.emit("fini")
	_manip = hors_visee if _t_recharge >= 0.0 else 0.0
	# --- composition, en tournant autour de la poignée
	v *= 1.0 - hors_visee
	var tr := _repos.interpolate_with(_vise, v)
	var po := pas + _r_pos.x + _r_choc.x + Vector3(-_r_regard.x.y, _r_regard.x.x, 0) * 0.0042 * lerpf(1.0, 0.2, v) + ap
	var ro := pas_r + _r_rot.x * lerpf(1.0, 0.45, v) + _r_regard.x * Vector3(0.9, 0.9, 0.7) * lerpf(1.0, 0.25, v) + ar
	po += (f.course[0] as Vector3) * co; ro += (f.course[1] as Vector3) * co
	po += Vector3(0.0, -0.05, 0.16) * _mur; ro += Vector3(24.0, 14.0, 0.0) * _mur
	po += Vector3(0.03, -0.30, 0.08) * baisse; ro += Vector3(-34.0, 10.0, -14.0) * baisse
	po += Vector3(0.05, -0.16, 0.05) * _nage; ro += Vector3(20, 20, -20) * _nage
	po += Vector3(0.012, -0.012, 0.01) * float(e.accroupi) * (1.0 - v); ro.z += -5.0 * float(e.accroupi) * (1.0 - v)
	var pg := tr * (f.poignee as Vector3); var rb := Basis.from_euler(_rad(ro))
	tr = Transform3D(rb * tr.basis, pg + rb * (tr.origin - pg) + po); transfo_arme = tr
	_armes[actuelle].transform = tr
	var ps := _pieces[actuelle]
	for p: String in ps: if _tr_piece.has(p): (ps[p] as Node3D).transform = _tr_piece[p]
	_cartouches.transform = _tr_piece.cartouches
	if actuelle == 2: _lampes[2].transform = _tr_piece.canons * (f.lampe as Transform3D)   # la lampe suit les canons quand ils basculent
	if _chargeur_pist.visible: _chargeur_pist.transform = _tr_piece.chargeur * (_chargeur_pist.get_meta("base") as Transform3D)
	# --- mains
	if _detente > 0.0 and f.plombs > 0:
		var q: Array = (md[1] as Array).duplicate(); q[6] = (q[6] as Quaternion) * Quaternion(Vector3.RIGHT, deg_to_rad(7.0 * _detente)); q[7] = (q[7] as Quaternion) * Quaternion(Vector3.RIGHT, deg_to_rad(5.0 * _detente)); md = [md[0], q]
	_armes[actuelle].visible = mode == "" or _range < 0.999
	if mode != "" and _mains_occupees(dt, pas, ph, al): _eclair_eteint(); return
	_bande.visible = bande_posee; if bande_posee: _montrer_bande(1.0)
	if actuelle == 2 and v > 0.0:   # en visée, l'œil passe au-dessus de la crosse : les doigts repliés ne doivent pas en dépasser à gauche
		var q: Array = (md[1] as Array).duplicate()
		for k: Array in [[8, 0.45], [9, 0.45], [10, 0.45], [12, 0.35], [13, 0.35]]: q[k[0]] = (q[k[0]] as Quaternion) * Quaternion(Vector3.BACK, -k[1] * v)
		md = [md[0], q]
	_bras_ik("d", tr * (md[0] as Transform3D), md[1], f.epaule_d + Vector3(0, -0.10 * baisse, 0), Vector3(0.7, -1.0, 0.2))
	if f.nom == "lampe":
		# main libre : le long du corps, elle ne monte qu'avec la course
		var libre := Transform3D(Basis.from_euler(_rad(Vector3(70.0 - 20.0 * sin(ph) * al, -60, 0))), Vector3(-0.24, -0.50 + 0.10 * co * (0.5 - 0.5 * sin(ph)), -0.20)); mg = [libre, mg[1]]; _bras_ik("g", mg[0], mg[1], f.epaule_g, Vector3(-0.6, -1.0, 0.4))
	else: _bras_ik("g", tr * (mg[0] as Transform3D), mg[1], f.epaule_g + Vector3(0, -0.10 * baisse, 0), Vector3(-0.6, -1.0, 0.2))
	if bande_posee: _bande.transform = _av["g"]
	# --- éclair de bouche
	if _t_eclair > 0.0:
		_t_eclair -= dt
		for m in _eclair: m.visible = _t_eclair > 0.0; m.transform = tr * (m.get_meta("tr") as Transform3D)

func _eclair_eteint() -> void:
	_t_eclair = 0.0
	for m in _eclair: m.visible = false

## Soin ou cocktail. Renvoie faux tant que l'arme n'est pas encore sortie du champ.
func _mains_occupees(dt: float, pas: Vector3, ph: float, al: float) -> bool:
	_t_mode += dt
	if _t_sortie >= 0.0: _t_sortie += dt; if _t_sortie > 0.22 or _range < 0.999: liberer_mains(true); return false
	if _range < 0.999: return false
	var bas := _s(0.0, 0.22, _t_sortie) if _t_sortie >= 0.0 else 0.0
	return _pose_soin(pas, bas) if mode == "soin" else _pose_cocktail(dt, pas, bas, ph, al)

func _pose_soin(pas: Vector3, bas: float) -> bool:
	var t := _t_mode; var leve := _s(0.26, 0.62, t) * (1.0 - _s(2.20, 2.48, t)) * (1.0 - bas)
	var u: float = _piste(t, [[0.66, 0.0], [1.02, 0.28], [1.10, 0.31], [1.46, 0.62], [1.54, 0.65], [1.98, 1.0]])
	var tire := sin(u * TOURS_BANDE * TAU); var serre := _s(1.98, 2.06, t) * (1.0 - _s(2.12, 2.2, t))
	# avant-bras gauche présenté en travers, face interne vers soi, qui répond à chaque tour
	var d := Vector3(0.84, 0.25 + 0.02 * tire, -0.48).normalized(); var w := Vector3(0.030, -0.068 + 0.004 * tire - 0.006 * serre, -0.455) + pas * 1.4 + Vector3(-0.10, -0.40, 0.06) * (1.0 - leve); var co := w - d * L_AVANT
	var fo := _base_os(d, Vector3(0.25, 0.55, 0.9)) * Basis(Vector3.UP, 0.10 * tire); var mg := _prise("poing_g", Transform3D.IDENTITY); var ou := _prise("ouverte_g", Transform3D.IDENTITY); var q: Array = _melange(ou, mg, 0.78 + 0.2 * serre)[1]
	_pose_bras("g", co + Vector3(-0.16, -0.26, 0.17).normalized() * L_BRAS, co, w, fo, fo * PrisesMain.LIE_G[1], q)
	# main droite : fait tourner le rouleau autour du bras
	_montrer_bande(u); _bande.transform = _av["g"]; var av: Transform3D = _av["g"]
	var i := clampi(int(u * SEG_BANDE), 0, SEG_BANDE) * 4; var p0 := _bande_p[i]; var p1 := _bande_p[i + 3]; var a := _angle_bande(u) - 0.75; var y := (p0.y + p1.y) * 0.5; var e := _section(y)
	var tendu := lerpf(0.046, 0.024, serre); var ro := Vector3(e.x + cos(a) * (e.y + tendu), y + 0.006, e.z + sin(a) * (e.w + tendu)); var c := av * ro
	var fin := _s(2.10, 2.46, t); var debut := 1.0 - _s(0.30, 0.64, t); c += Vector3(0.16, -0.30, 0.10) * maxf(maxf(fin, debut), bas)
	var z := -d; var x := Vector3.UP.cross(z).normalized(); var rb := Basis(x, z.cross(x), z) * Basis(Vector3.BACK, 0.5 * sin(a + 0.6) - 0.25); var rt := Transform3D(rb, c)
	_rouleau.visible = true; _rouleau.transform = rt * Transform3D(Basis(Vector3.BACK, u * 20.0), Vector3.ZERO)
	var md := _prise("bandage_d", rt); _bras_ik("d", md[0], md[1], Vector3(0.24, -0.38, 0.10), Vector3(0.9, -0.8, 0.3))
	# ruban tendu entre le bras et le rouleau
	_ruban.visible = u > 0.0 and fin < 0.05 and bas <= 0.0
	if _ruban.visible:
		var r0 := rt * Vector3(0, 0, 0.0145); var r1 := rt * Vector3(0, 0, -0.0145); var b0 := av * p0; var b1 := av * p1; var n := (r0 - b0).cross(b1 - b0).normalized(); var cr := (r0 + r1 - b0 - b1) * 0.5; var tg := (c - av * Vector3(e.x, y, e.z)).cross(av.basis.y).normalized(); if tg.dot(cr) > 0.0: tg = -tg
		r0 += tg * 0.021; r1 += tg * 0.021; var im := ImmediateMesh.new(); im.surface_begin(Mesh.PRIMITIVE_TRIANGLE_STRIP)
		for k in 2: im.surface_set_normal(n); im.surface_set_tangent(Plane(cr.normalized(), 1.0)); im.surface_set_uv(Vector2(k * 0.5, 0)); im.surface_add_vertex(b0 if k == 0 else r0); im.surface_set_normal(n); im.surface_set_tangent(Plane(cr.normalized(), 1.0)); im.surface_set_uv(Vector2(k * 0.5, 0.35)); im.surface_add_vertex(b1 if k == 0 else r1)
		im.surface_end(); _ruban.mesh = im
	for k: Array in [["g1", 0.66], ["g2", 1.10], ["g3", 1.54]]: if _marque(k[0], t, k[1]): evenement.emit("son:gaze")
	if t >= DUREE_SOIN: mode = ""; bande_posee = true; _rouleau.visible = false; _ruban.visible = false; evenement.emit("soin_fini")
	return true

func _pose_cocktail(dt: float, pas: Vector3, bas: float, ph: float, al: float) -> bool:
	var leve := _s(0.28, 0.66, _t_mode) * (1.0 - bas); if _t_jet >= 0.0: _t_jet += dt
	var j := maxf(0.0, _t_jet); var po: Vector3 = _piste(j, [[0.0, Vector3(0.150, -0.150, -0.430)], [0.24, Vector3(0.265, 0.045, -0.300)], [0.36, Vector3(0.060, 0.050, -0.560)], [0.58, Vector3(-0.040, -0.420, -0.420)]]); var ro: Vector3 = _piste(j, [[0.0, Vector3(-10, 12, -6)], [0.24, Vector3(44, -6, -24)], [0.36, Vector3(-52, 10, 6)], [0.58, Vector3(-95, 20, 14)]])
	var rt := Transform3D(Basis.from_euler(_rad(ro + Vector3(sin(_temps * 1.3) * 1.2, 0, sin(ph) * 1.5 * al))), po + pas * 1.5 + Vector3(0.05, -0.36, 0.06) * (1.0 - leve))
	_bouteille.transform = rt; _bouteille.visible = j < 0.35
	if _marque("feu", _t_mode, 0.62): _flamme.restart(); _flamme.emitting = true; evenement.emit("cocktail_allume")
	var lache := _s(0.33, 0.42, j); var md := _melange(_prise("bouteille_d", rt), [(rt * (PrisesMain.PRISES["bouteille_d"][0] as Transform3D)), PrisesMain.PRISES["ouverte_d"][1]], lache)
	_bras_ik("d", md[0], md[1], Vector3(0.24, -0.34, 0.14), Vector3(0.9, -0.8, 0.2))
	var mg := _prise("ouverte_g", Transform3D(Basis.from_euler(_rad(Vector3(70, -60, 0))), Vector3(-0.24, -0.56, -0.20))); _bras_ik("g", mg[0], mg[1], Vector3(-0.17, -0.40, 0.0), Vector3(-0.6, -1.0, 0.4))
	if bande_posee: _bande.transform = _av["g"]
	if j > 0.0 and _marque("lache", j, 0.35): _flamme.emitting = false; evenement.emit("cocktail_lache")
	if j >= 0.60: mode = ""; _t_jet = -1.0; _bouteille.visible = false
	return true

func _recharge_fusil(t: float) -> Array:
	var P := Vector3(-0.007, 0.040, -0.008)
	var tourne := func(a: float, d: Vector3) -> Transform3D: var b := Basis(Vector3.RIGHT, deg_to_rad(a)); return Transform3D(b, P - b * P + d)
	var a: float = _piste(t, [[0.36, 0.0], [0.52, 24.0], [0.62, 26.0], [1.12, 26.0], [1.34, 22.0], [1.50, 0.0]])
	var d: Vector3 = _piste(t, [[0.42, Vector3.ZERO], [0.56, Vector3(-0.01, -0.06, -0.02)], [0.80, Vector3(-0.16, -0.46, 0.16)], [0.98, Vector3(-0.16, -0.46, 0.16)], [1.30, Vector3(-0.005, -0.045, -0.012)], [1.40, Vector3.ZERO]])
	_tr_piece.chargeur = tourne.call(a, d)
	(_pieces[0]["chargeur"] as Node3D).visible = not (t > 0.80 and t < 0.98)
	if _marque("tour", t, 0.05): evenement.emit("son:froisse")
	if _marque("ote", t, 0.44): evenement.emit("son:chargeur"); _r_choc.v += Vector3(0, -0.10, 0)
	if _marque("jette", t, 0.80): evenement.emit("ejecter_chargeur")
	if _marque("met", t, 1.48): evenement.emit("son:chargeur"); evenement.emit("charge"); _r_choc.v += Vector3(0, 0.20, 0.05)
	var fin := 2.5; var mg := _suit(t, [[0, "fusil_g", _tr_piece.arme, 0], [0.34, "fusil_charg", _tr_piece.chargeur, 0.28, Vector3(-0.03, -0.05, 0)], [2.05, "fusil_g", _tr_piece.arme, 0.42, Vector3(-0.045, -0.04, 0)]])
	var md := _prise("fusil_d", Transform3D.IDENTITY); var ap: Vector3; var ar: Vector3
	if _recharge_vide:
		fin = 3.25
		var z: float = _piste(t, [[2.32, 0.0], [2.48, 0.085], [2.52, 0.085], [2.57, 0.0]]); _tr_piece.levier = Transform3D(Basis.IDENTITY, Vector3(0, 0, z))
		var zm := Transform3D(Basis.IDENTITY, Vector3(0, 0, minf(z if t < 2.53 else 0.085, 0.085)))
		md = _suit(t, [[0, "fusil_d", _tr_piece.arme, 0], [2.28, "fusil_armer", zm, 0.36, Vector3(0.05, 0.0, 0.0)], [2.98, "fusil_d", _tr_piece.arme, 0.38, Vector3(0.05, 0, 0)]])
		if _marque("arme1", t, 2.36): evenement.emit("son:arme")
		if _marque("arme2", t, 2.55): _r_choc.v += Vector3(0, 0.05, -0.18)
		ap = _piste(t, [[0, Vector3.ZERO], [0.30, Vector3(-0.055, 0.045, 0.03)], [1.65, Vector3(-0.055, 0.050, 0.03)], [2.15, Vector3(-0.035, 0.030, 0.0)], [2.75, Vector3(-0.035, 0.030, 0.0)], [fin, Vector3.ZERO]]); ar = _piste(t, [[0, Vector3.ZERO], [0.30, Vector3(9, 7, -24)], [1.65, Vector3(10, 7, -26)], [2.15, Vector3(5, 8, 16)], [2.75, Vector3(5, 8, 16)], [fin, Vector3.ZERO]])
	else:
		ap = _piste(t, [[0, Vector3.ZERO], [0.30, Vector3(-0.055, 0.045, 0.03)], [1.65, Vector3(-0.055, 0.050, 0.03)], [fin, Vector3.ZERO]]); ar = _piste(t, [[0, Vector3.ZERO], [0.30, Vector3(9, 7, -24)], [1.65, Vector3(10, 7, -26)], [fin, Vector3.ZERO]])
	if t >= fin - dt_min: (_pieces[0]["chargeur"] as Node3D).visible = true
	return [ap, ar, md, mg]

const dt_min := 0.05

func _recharge_pistolet(t: float) -> Array:
	var h := Vector3(0, 0.988, -0.155).normalized()
	var d: Vector3 = _piste(t, [[0.70, Vector3(-0.16, -0.36, 0.14)], [1.06, -h * 0.085 + Vector3(-0.002, 0, 0)], [1.22, Vector3.ZERO]]); _tr_piece.chargeur = Transform3D(Basis.IDENTITY, d); _chargeur_pist.visible = t > 0.70 and t < 1.24
	if _marque("ote", t, 0.16): evenement.emit("son:chargeur"); evenement.emit("ejecter_chargeur")
	if _marque("met", t, 1.21): evenement.emit("son:chargeur"); evenement.emit("charge"); _r_choc.v += Vector3(0, 0.22, 0)
	var glisse := Transform3D(Basis.IDENTITY, d - h * (0.052 * _s(1.02, 1.2, t))); var poche := Transform3D(Basis.IDENTITY, Vector3(-0.16, -0.36, 0.14))
	var et := [[0, "pistolet_g", _tr_piece.arme, 0], [0.62, "pistolet_charg", poche, 0.46, Vector3(-0.05, 0, 0)], [0.63, "pistolet_charg", glisse, 0.001]]
	var ap: Vector3; var ar: Vector3
	if _recharge_vide:
		_tr_piece.culasse.origin.z = _piste(t, [[1.72, 0.030], [1.82, 0.036], [1.84, 0.036], [1.89, 0.0]]); var zc := Transform3D(Basis.IDENTITY, Vector3(0, 0, _piste(t, [[1.72, 0.030], [1.82, 0.036], [1.98, 0.055]])))
		et += [[1.70, "pistolet_culasse", zc, 0.38, Vector3(-0.09, 0.02, 0)], [2.36, "pistolet_g", _tr_piece.arme, 0.40, Vector3(-0.09, 0.0, 0)]]
		if _marque("cul", t, 1.83): evenement.emit("son:arme"); _culasse_ouverte = false; _r_choc.v += Vector3(0, 0.03, -0.16)
		ap = _piste(t, [[0, Vector3.ZERO], [0.30, Vector3(-0.02, 0.055, 0.045)], [1.25, Vector3(-0.02, 0.058, 0.045)], [1.62, Vector3(-0.01, 0.035, 0.05)], [2.0, Vector3(-0.01, 0.03, 0.05)], [2.45, Vector3.ZERO]]); ar = _piste(t, [[0, Vector3.ZERO], [0.30, Vector3(24, 10, -20)], [1.25, Vector3(25, 10, -21)], [1.62, Vector3(7, 14, -8)], [2.0, Vector3(6, 14, -8)], [2.45, Vector3.ZERO]])
	else:
		et.append([1.78, "pistolet_g", _tr_piece.arme, 0.42, Vector3(-0.06, -0.02, 0)])
		ap = _piste(t, [[0, Vector3.ZERO], [0.30, Vector3(-0.02, 0.055, 0.045)], [1.25, Vector3(-0.02, 0.058, 0.045)], [1.95, Vector3.ZERO]]); ar = _piste(t, [[0, Vector3.ZERO], [0.30, Vector3(24, 10, -20)], [1.25, Vector3(25, 10, -21)], [1.95, Vector3.ZERO]])
	return [ap, ar, _prise("pistolet_d", Transform3D.IDENTITY), _suit(t, et)]

func _recharge_chasse(t: float) -> Array:
	var P := Vector3(0, 0.034, -0.052); var an: float = _piste(t, [[0.16, 0.0], [0.48, -33.0], [2.10, -33.0], [2.30, 0.0]]); var b := Basis(Vector3.RIGHT, deg_to_rad(an)); var bas := Transform3D(b, P - b * P); _tr_piece.canons = bas
	var c := bas * Transform3D(Basis.IDENTITY, Vector3(0, 0.0728, 0.002)); var devant := bas * Transform3D(Basis.IDENTITY, Vector3(0, 0.0728, 0.080)); var poche := Transform3D(Basis(Vector3.RIGHT, 0.5), Vector3(-0.20, -0.34, 0.20))
	var k := _s(0.86, 1.36, t); var q := poche.interpolate_with(devant, k); q = q.interpolate_with(c, _s(1.40, 1.60, t)); _tr_piece.cartouches = q; _cartouches.visible = t > 0.86 and t < 2.24
	if _marque("ouvre", t, 0.18): evenement.emit("son:chargeur")
	if _marque("ejecte", t, 0.46): evenement.emit("ejecter_cartouches"); _r_choc.v += Vector3(0, -0.16, 0.05)
	if _marque("met", t, 1.56): evenement.emit("son:cartouche"); evenement.emit("charge")
	if _marque("ferme", t, 2.27): evenement.emit("son:ferme"); _r_choc.v += Vector3(0, 0.24, 0.10)
	var main := q if t < 1.52 else devant.interpolate_with(c, 0.55)
	var mg := _suit(t, [[0, "pompe_g", bas, 0], [0.86, "cartouches", main, 0.36, Vector3(-0.05, -0.04, 0)], [2.02, "pompe_g", bas, 0.40, Vector3(-0.06, -0.05, 0)]])
	var ap: Vector3 = _piste(t, [[0, Vector3.ZERO], [0.40, Vector3(-0.045, 0.02, -0.01)], [1.7, Vector3(-0.045, 0.028, -0.01)], [2.85, Vector3.ZERO]]); var ar: Vector3 = _piste(t, [[0, Vector3.ZERO], [0.40, Vector3(14, 15, -12)], [1.7, Vector3(15, 15, -13)], [2.35, Vector3(6, 8, -8)], [2.85, Vector3.ZERO]])
	return [ap, ar, _prise("pompe_d", Transform3D.IDENTITY), mg]

# ---------------------------------------------------------------- cinématique inverse

static func _base_os(y: Vector3, ref: Vector3) -> Basis:
	var z := (ref - y * ref.dot(y)).normalized(); return Basis(y.cross(z), y, z)

func _bras_ik(c: String, main: Transform3D, doigts: Array, epaule: Vector3, pole: Vector3) -> void:
	var w := main.origin; var s := epaule; var v := w - s; var d := v.length(); var maxi_ := (L_BRAS + L_AVANT) * 0.985
	var dir := v / maxf(d, 1e-5)
	if d > maxi_: s = w - dir * maxi_; d = maxi_   # l'épaule suit : la main ne lâche jamais l'arme
	var pl := (pole - dir * pole.dot(dir)).normalized(); var ca := clampf((L_BRAS * L_BRAS + d * d - L_AVANT * L_AVANT) / (2.0 * L_BRAS * d), -1.0, 1.0)
	var coude := s + (dir * ca + pl * sqrt(maxf(0.0, 1.0 - ca * ca))) * L_BRAS
	var lie: Array[Basis] = PrisesMain.LIE_D if c == "d" else PrisesMain.LIE_G
	var mb := main.basis.orthonormalized()
	# poignet plié au plus d'une soixantaine de degrés (une trentaine pour recharger) : au-delà c'est le coude qui s'écarte, comme un vrai bras
	var droit := (mb * lie[1].transposed()).y; var av := (w - coude).normalized(); var pli := av.angle_to(droit)
	var mx := PLI_MAX_D if c == "d" else lerpf(PLI_MAX_G, 0.55, _manip)
	if pli > mx and pli < 3.1: coude = w - av.rotated(av.cross(droit).normalized(), pli - mx) * L_AVANT; s = coude + (s - coude).normalized() * L_BRAS
	_pose_bras(c, s, coude, w, _base_os((w - coude).normalized(), (mb * lie[1].transposed()).z), mb, doigts)   # la torsion du poignet passe dans l'avant-bras

## Pose un bras dont épaule, coude et poignet sont connus ; fo = repère de l'avant-bras, mb = celui de la main.
func _pose_bras(c: String, s: Vector3, coude: Vector3, _w: Vector3, fo: Basis, mb: Basis, doigts: Array) -> void:
	var lie: Array[Basis] = PrisesMain.LIE_D if c == "d" else PrisesMain.LIE_G; _av[c] = Transform3D(fo, coude)
	var ar := _base_os((coude - s).normalized(), (fo * lie[0].transposed()).z)
	var p := _tronc.affine_inverse() * Transform3D(ar, s)
	var i: int = _os["Arm_1_" + c]; _sk.set_bone_pose_position(i, p.origin); _sk.set_bone_pose_rotation(i, p.basis.get_rotation_quaternion())
	_sk.set_bone_pose_rotation(_os["Arm_2_" + c], (ar.transposed() * fo).get_rotation_quaternion())
	_sk.set_bone_pose_rotation(_os["Hand_1_" + c], (fo.transposed() * mb).get_rotation_quaternion())
	for k in 17: _sk.set_bone_pose_rotation(_os[PrisesMain.NOMS[k] + "_" + c], doigts[k])
