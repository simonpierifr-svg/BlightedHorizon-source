extends CharacterBody3D
## Un infecté : sens, mémoire, déplacement, attaque, blessures par zone, puis corps physique.
signal tue

enum Etat { ERRER, ECOUTER, CHERCHER, POURSUIVRE, ATTAQUER, TITUBER, CHUTE, MORT }
const NOMS_ETAT := ["errer", "écouter", "chercher", "poursuivre", "attaquer", "tituber", "chute", "mort"]
const Commun := preload("res://infectes/commun.gd")
const Posture := preload("res://infectes/posture.gd")
const Corps := preload("res://infectes/corps.gd")
const Effets := preload("res://infectes/effets.gd")
const MODELES := ["Rodeur", "Femme", "Hazmat", "Ouvrier", "Soldat", "Ecorche"]
## Aspect par modèle : yeux dans la pose de repos (gauche, droit), teinte, terne, vernis, sale, santé
const ASPECT := {
	"Rodeur": {"uv": [0.374, 0.8], "yeux": [Vector3(0.0462, 1.6572, 0), Vector3(-0.0175, 1.6549, 0)], "terne": 0.40, "teinte": Vector3(0.80, 0.82, 0.80), "vernis": 0.0, "sante": 100.0},
	"Femme": {"uv": [0.376, 0.65], "yeux": [Vector3(0.0408, 1.6784, 0), Vector3(-0.0228, 1.6804, 0)], "terne": 0.35, "teinte": Vector3(0.85, 0.85, 0.85), "vernis": 0.0, "sante": 85.0},
	"Hazmat": {"uv": [0.401, 0.7], "terne": 0.30, "teinte": Vector3(0.80, 0.80, 0.72), "vernis": 0.75, "sante": 120.0},
	"Ouvrier": {"uv": [0.326, 0.68], "yeux": [Vector3(0.0462, 1.6701, 0), Vector3(-0.0191, 1.6671, 0)], "terne": 0.35, "teinte": Vector3(0.85, 0.85, 0.85), "vernis": 0.0, "sante": 115.0},
	"Soldat": {"uv": [0.282, 0.48], "yeux": [Vector3(0.0458, 1.6969, 0), Vector3(-0.0228, 1.6943, 0)], "terne": 0.25, "teinte": Vector3(0.90, 0.90, 0.88), "vernis": 0.0, "sante": 140.0},
	"Ecorche": {"uv": [0.44, 0.95], "nu": 1.0, "yeux": [Vector3(0.0309, 1.6857, 0), Vector3(-0.0426, 1.6844, 0)], "terne": 0.15, "teinte": Vector3(0.90, 0.88, 0.88), "vernis": 0.0, "sante": 90.0},
}

@export var modele: String = "" ## Rodeur, Femme, Hazmat, Ouvrier, Soldat, Ecorche (vide : au hasard)
@export var graine: int = 0     ## 0 : au hasard
@export var vue_distance := 30.0
@export var degats := 14.0
@export var vitesse_course := 3.5
@export var ia := true          ## faux : ne fait rien (photos)

var sante := 100.0
var etat: Etat = Etat.ERRER
var joueur: Node3D
var monde: Node3D
var foyer := Vector3.ZERO
var cible := Vector3.ZERO
var blessures := {"tete": 0.0, "tronc": 0.0, "bras_g": 0.0, "bras_d": 0.0, "jambe_g": 0.0, "jambe_d": 0.0}
var perception := 0.0
var squelette: Skeleton3D
var maillage: MeshInstance3D
var arbre: AnimationTree
var posture: Posture
var simulateur: PhysicalBoneSimulator3D
var zones := {}
var corps_fige := false
var frappes_portees := 0

static var _commun: Commun
static var _racine_anim: AnimationNodeBlendTree
static var _cache_maillage := {}
static var _cache_matiere := {}
static var _compteur := 0
static var _frappeurs := {}     # infectés en train de frapper
static var _chasseurs := {}     # infectés en poursuite
static var _chemins_image := -1
static var _chemins_nb := 0

var _rng := RandomNumberGenerator.new()
var _num := 0
var _mat: ShaderMaterial
var _taches := PackedVector4Array()
var _voix: AudioStreamPlayer3D
var _timbre := 1.0
var _t := 0.0                   # temps passé dans l'état
var _temps := 0.0
var _duree := 0.0
var _phase := 0.0               # cycle de marche, 0 à 1
var _v := 0.0                   # vitesse voulue lissée
var _v_voulue := 0.0
var _dir := Vector3.ZERO
var _recul := Vector3.ZERO
var _pas := 0.0                 # vitesse réelle de l'image d'animation
var _cap := 0.0
var _acc_anim := 0.0
var _acc_phys := 0.0
var _dist := 0.0
var _visible := false
var _vu_a := -99.0
var _vu_pos := Vector3.ZERO
var _vu_vit := Vector3.ZERO
var _j_prec := Vector3.ZERO
var _etapes := 0
var _bruit_pos := Vector3.ZERO
var _bruit_dans := -1.0
var _alerte_dans := -1.0
var _chemin := PackedVector3Array()
var _ic := 0
var _repath := 0.0
var _cote := 0.0
var _longe := false
var _degage_t := 0.0          ## dégagement forcé : obstacle bas que les rayons ne voient pas
var _degage_d := Vector3.ZERO
var _echecs := 0
var _enjambe := false
var _genoux := {}               ## os du tibia -> flexion permise juste après la mort (°)
var _longe_t := 0.0
var _longe_d := 0.0
var _garde_dir := 0.0
var _bloque := 0.0
var _pos_test := Vector3.ZERO
var _frappe_t := -1.0
var _frappe_faite := false
var _repos_frappe := 0.0
var _variante := 1.0
var _prochaine_voix := 0.0
var _penser_dans := 0.0
var _choc := 0.0
var _chute_etape := 0
var _tombes := {}
var _incl := Vector3.UP
var _mort_t := 0.0
var _calme := 0.0
var _presse := false
var _i_filet := 0

static func commun() -> Commun:
	if _commun == null: _commun = load("res://infectes/modeles/commun.res")
	return _commun

func _ready() -> void:
	add_to_group("infectes")
	_compteur += 1; _num = _compteur
	if graine != 0: _rng.seed = graine
	else: _rng.randomize()
	if modele == "" or not MODELES.has(modele): modele = MODELES[_rng.randi() % 6]
	foyer = global_position; cible = foyer; _pos_test = foyer
	_cap = rotation.y; _variante = _rng.randf_range(0.86, 1.14); _timbre = _rng.randf_range(0.84, 1.10)
	_penser_dans = _rng.randf() * 0.25; _repath = _rng.randf() * 0.4; _prochaine_voix = _rng.randf_range(1.0, 9.0);
	_cote = 1.0 if _rng.randf() < 0.5 else -1.0
	_duree = _rng.randf_range(0.5, 6.0)
	sante = ASPECT[modele].sante
	_monter_modele()
	if not is_instance_valid(joueur): joueur = get_tree().get_first_node_in_group("joueur")
	Effets.de(self)

# ------------------------------------------------------------------ montage

func _monter_modele() -> void:
	var c := commun(); var piv: Node3D = $Modele
	piv.position.y = 0.012
	squelette = Skeleton3D.new(); squelette.name = "Skeleton3D"
	for i in c.noms.size():
		squelette.add_bone(c.noms[i])
	for i in c.noms.size():
		squelette.set_bone_parent(i, c.parents[i]); squelette.set_bone_rest(i, c.repos[i])
	squelette.reset_bone_poses()
	squelette.modifier_callback_mode_process = Skeleton3D.MODIFIER_CALLBACK_MODE_PROCESS_MANUAL
	piv.add_child(squelette)
	maillage = MeshInstance3D.new(); maillage.name = "Corps"
	maillage.mesh = _maillage_de(modele); maillage.skin = c.peau; maillage.layers = Effets.COUCHE_INFECTES
	squelette.add_child(maillage); maillage.skeleton = NodePath("..")
	_matiere()
	posture = Posture.new(); posture.name = "Posture"; posture.repos = c.repos; squelette.add_child(posture); posture.preparer(squelette, _rng)
	simulateur = PhysicalBoneSimulator3D.new(); simulateur.name = "Corps_physique"; squelette.add_child(simulateur)
	zones = Corps.monter(squelette, simulateur, self)
	for os: String in Corps.ZONES: posture.zones.append(squelette.find_bone(os))
	for os: String in ["Spine_011", "Spine3_014", "Neck", "LeftShoulder_034", "RightShoulder_015"]: posture.entre.append(squelette.find_bone(os))
	# mélange d'animations, avancé à la main pour doser le coût
	if _racine_anim == null: _racine_anim = _creer_arbre()
	arbre = AnimationTree.new(); arbre.name = "Animations"; arbre.callback_mode_process = AnimationMixer.ANIMATION_CALLBACK_MODE_PROCESS_MANUAL
	arbre.add_animation_library("", c.animations); arbre.tree_root = _racine_anim
	piv.add_child(arbre); arbre.root_node = NodePath(".."); arbre.active = true
	_phase = _rng.randf()
	arbre["parameters/repos_v/scale"] = _rng.randf_range(0.8, 1.15)
	arbre["parameters/repos_s/seek_request"] = _rng.randf() * 5.3
	arbre["parameters/marche_s/seek_request"] = _phase * 40.0 / 30.0
	arbre["parameters/course_s/seek_request"] = _phase * 0.8
	arbre.advance(0.0)
	_voix = AudioStreamPlayer3D.new(); _voix.unit_size = 5.0; _voix.max_distance = 55.0; _voix.position.y = 1.6; _voix.max_polyphony = 1; add_child(_voix)

## Garde en mémoire maillages, textures et shader : aucune lecture de disque quand un infecté naît en pleine partie.
static func precharger() -> void:
	commun()
	for m: String in MODELES: _maillage_de(m); _matiere_de(m)

static func _maillage_de(m: String) -> Mesh:
	if not _cache_maillage.has(m): _cache_maillage[m] = load("res://infectes/modeles/%s.res" % m)
	return _cache_maillage[m]

static func _matiere_de(m: String) -> ShaderMaterial:
	if not _cache_matiere.has(m):
		var x := ShaderMaterial.new(); x.shader = load("res://infectes/infecte.gdshader"); var base := "res://import/Infecte_%s/Infecte_%s_corps_" % [m, m]
		x.set_shader_parameter("couleur", load(base + "base.jpg"))
		x.set_shader_parameter("relief", load(base + ("normal.png" if ResourceLoader.exists(base + "normal.png") else "normal.jpg")))
		x.set_shader_parameter("bruit", load("res://infectes/textures/bruit.png"));
		x.set_shader_parameter("detail_peau", load("res://infectes/textures/detail_peau.res")); x.set_shader_parameter("detail_tissu", load("res://infectes/textures/detail_tissu.res"))
		x.set_shader_parameter("uv_corps", ASPECT[m].uv[0]); x.set_shader_parameter("uv_tete", ASPECT[m].uv[1]); x.set_shader_parameter("torse_nu", ASPECT[m].get("nu", 0.0)); _cache_matiere[m] = x
	return _cache_matiere[m]

func _matiere() -> void:
	var a: Dictionary = ASPECT[modele]; var m := _matiere_de(modele).duplicate() as ShaderMaterial
	m.set_shader_parameter("graine", _rng.randf() * 10.0)
	m.set_shader_parameter("humide", _rng.randf_range(0.65, 0.95)); m.set_shader_parameter("sale", _rng.randf_range(0.55, 0.95))
	m.set_shader_parameter("terne", a.terne); m.set_shader_parameter("vernis", a.vernis); m.set_shader_parameter("teinte", a.teinte * _rng.randf_range(0.88, 1.06))
	if a.has("yeux"): m.set_shader_parameter("oeil_g", a.yeux[0]); m.set_shader_parameter("oeil_d", a.yeux[1])
	_taches.resize(14); _mat = m; maillage.material_override = m

static func _creer_arbre() -> AnimationNodeBlendTree:
	var b := AnimationNodeBlendTree.new()
	for x: Array in [["repos", "idle"], ["marche", "walk"], ["course", "run"]]:
		var a := AnimationNodeAnimation.new(); a.animation = x[1]; b.add_node(x[0], a)
		var s := AnimationNodeTimeSeek.new(); b.add_node(x[0] + "_s", s); b.connect_node(x[0] + "_s", 0, x[0])
		b.add_node(x[0] + "_v", AnimationNodeTimeScale.new()); b.connect_node(x[0] + "_v", 0, x[0] + "_s")
	b.add_node("allure", AnimationNodeBlend2.new()); b.connect_node("allure", 0, "marche_v"); b.connect_node("allure", 1, "course_v")
	b.add_node("avance", AnimationNodeBlend2.new()); b.connect_node("avance", 0, "repos_v"); b.connect_node("avance", 1, "allure")
	# les cycles continuent même sans poids, pour garder la phase
	(b.get_node("allure") as AnimationNodeBlend2).sync = true; (b.get_node("avance") as AnimationNodeBlend2).sync = true
	var prec := "avance"
	for x: Array in [["frappe", "punch", 0.12, 0.35, false], ["frappe_haut", "punch", 0.15, 0.35, true], ["choc", "titube", 0.10, 0.45, false], ["tombe", "chute", 0.18, 0.0, false], ["leve", "releve", 0.35, 0.5, false]]:
		var a := AnimationNodeAnimation.new(); a.animation = x[1]; b.add_node(x[0] + "_a", a)
		b.add_node(x[0] + "_v", AnimationNodeTimeScale.new()); b.connect_node(x[0] + "_v", 0, x[0] + "_a")
		var o := AnimationNodeOneShot.new(); o.fadein_time = x[2]; o.fadeout_time = x[3]
		if x[4]:
			o.filter_enabled = true; var c := commun(); var haut := c.noms.find("Spine_011")
			for i in c.noms.size():
				var p := i
				while p > 0 and p != haut: p = c.parents[p]
				if p == haut: o.set_filter_path(NodePath("Skeleton3D:" + c.noms[i]), true)
		b.add_node(x[0], o); b.connect_node(x[0], 0, prec); b.connect_node(x[0], 1, x[0] + "_v"); prec = x[0]
	b.connect_node("output", 0, prec)
	return b

func _jouer(nom: String, vitesse := 1.0) -> void:
	arbre["parameters/%s_v/scale" % nom] = vitesse
	arbre["parameters/%s/request" % nom] = AnimationNodeOneShot.ONE_SHOT_REQUEST_FIRE

func _couper(nom: String) -> void:
	arbre["parameters/%s/request" % nom] = AnimationNodeOneShot.ONE_SHOT_REQUEST_FADE_OUT

# ------------------------------------------------------------------ boucle

func _physics_process(dt: float) -> void:
	_temps += dt
	if etat == Etat.MORT: _suivre_corps(dt); return
	var cam := get_viewport().get_camera_3d()
	var obs := joueur.global_position if is_instance_valid(joueur) else (cam.global_position if cam else global_position)
	_dist = global_position.distance_to(obs)
	if cam: _dist = minf(_dist, global_position.distance_to(cam.global_position))
	# loin : déplacements moins fréquents, plus grands
	_acc_phys += dt
	var n := 1 if _dist < 30.0 else (2 if _dist < 60.0 else 4)
	if (Engine.get_physics_frames() + _num) % n != 0: return
	dt = _acc_phys; _acc_phys = 0.0
	_t += dt
	if ia:
		_penser_dans -= dt
		if _penser_dans <= 0.0: _penser_dans = 0.12 if _dist < 25.0 else 0.28; _percevoir(maxf(0.12, _penser_dans))
		_delais(dt); _agir(dt)
	_avancer(dt)
	if _dist < 16.0 and (Engine.get_physics_frames() + _num) % 2 == 0: _sonder_pieds()
	posture.pieds_actifs = _dist < 16.0

func _process(dt: float) -> void:
	if etat == Etat.MORT: return
	_acc_anim += dt
	var n := 1 if _dist < 22.0 else (2 if _dist < 45.0 else 4)
	if (Engine.get_process_frames() + _num) % n != 0: return
	_animer(_acc_anim); _acc_anim = 0.0

func _animer(d: float) -> void:
	var c := commun()
	# marche et course partagent la phase ; l'avance suit exactement la vitesse des pieds au sol
	var mel := smoothstep(1.35, 2.2, _v)
	var foulee := lerpf(0.857 * 4.0 / 3.0, 2.45 * 0.8, mel)
	var f := maxf(_v, 0.0) / foulee
	var tourne := absf(wrapf(_cap - rotation.y, -PI, PI))
	if _v < 0.1 and tourne > 0.35 and etat < Etat.TITUBER: f = 0.55
	arbre["parameters/marche_v/scale"] = f * 4.0 / 3.0; arbre["parameters/course_v/scale"] = f * 0.8
	arbre["parameters/allure/blend_amount"] = mel
	var av: float = arbre["parameters/avance/blend_amount"]
	arbre["parameters/avance/blend_amount"] = move_toward(av, clampf(maxf(_v / 0.35, minf(tourne * 1.2, 0.8) if f > 0.0 else 0.0), 0.0, 1.0), d * 3.5)
	var avant := _phase; _phase = fposmod(_phase + f * d, 1.0)
	var courbe: PackedFloat32Array = c.vitesses["walk"]
	_pas = _v * lerpf(courbe[int(_phase * courbe.size()) % courbe.size()] / 0.857, 1.0, mel)
	if _dist < 28.0 and _v > 0.15:
		if (avant < 0.18 and _phase >= 0.18) or (avant < 0.68 and _phase >= 0.68): _bruit_pas()
	posture.bouge = clampf(_v / 2.5, 0.0, 1.0)
	posture.boite = (signf(blessures.jambe_g - blessures.jambe_d) if absf(blessures.jambe_g - blessures.jambe_d) > 10.0 else 0.0) * absf(sin(_phase * PI)) * clampf(_v, 0.0, 1.0)
	_regarder()
	arbre.advance(d); squelette.advance(d)

func _regarder() -> void:
	var p := 0.0
	if is_instance_valid(joueur) and etat in [Etat.POURSUIVRE, Etat.ATTAQUER] or (etat == Etat.ECOUTER and perception > 0.25 and is_instance_valid(joueur)):
		posture.regard = squelette.global_transform.affine_inverse() * (joueur.global_position + Vector3.UP * 1.55); p = 1.0
	elif etat in [Etat.ECOUTER, Etat.CHERCHER]:
		posture.regard = squelette.global_transform.affine_inverse() * (cible + Vector3.UP * 1.3); p = 0.8
	var v := posture.regard
	if v.z > 0.3: p *= 0.3
	posture.regard_poids = p

func _bruit_pas() -> void:
	var m := "terre"
	if is_instance_valid(monde) and monde.has_method("matiere"): m = str(monde.matiere(global_position))
	var fam := "Stone" if m in ["pierre", "bois", "metal"] else ("Water" if m == "eau" else "Grass")
	Effets.de(self).bruit(fam, global_position, -16.0 + minf(_v, 3.5) * 2.2, 0.85)

func _sonder_pieds() -> void:
	var e := get_world_3d().direct_space_state; var base := global_position.y; var k := 0
	for os: String in ["LeftFoot_04", "RightFoot_08"]:
		var p: Vector3 = zones[os].global_position
		var q := PhysicsRayQueryParameters3D.create(Vector3(p.x, base + 0.6, p.z), Vector3(p.x, base - 0.6, p.z), 1)
		var r := e.intersect_ray(q)
		if r.is_empty(): posture.sol[k] = 0.0; posture.pentes[k] = Vector3.UP
		else: posture.sol[k] = r.position.y - base; posture.pentes[k] = ($Modele as Node3D).global_basis.inverse() * r.normal
		k += 1

# ------------------------------------------------------------------ sens

func _oeil() -> Vector3: return global_position + Vector3.UP * 1.6 - global_basis.z * 0.12

func _percevoir(dt: float) -> void:
	if not is_instance_valid(joueur): joueur = get_tree().get_first_node_in_group("joueur"); return
	var pj := joueur.global_position; var vj: Vector3 = joueur.get("velocity") if joueur.get("velocity") is Vector3 else Vector3.ZERO
	_visible = false
	if joueur.get("sante") is float or joueur.get("sante") is int:
		if float(joueur.get("sante")) <= 0.0:
			perception = 0.0
			if etat in [Etat.POURSUIVRE, Etat.ATTAQUER]: _changer(Etat.ERRER)
			return
	var acc: bool = joueur.get("accroupi") == true; var lampe: bool = joueur.get("lampe_allumee") == true or joueur.get("lampe") == true
	var portee := vue_distance * (0.55 if acc else 1.0) * (1.45 if lampe else 1.0) * (1.4 if etat == Etat.POURSUIVRE else 1.0)
	var d := global_position.distance_to(pj)
	if d < portee:
		var v := (pj - global_position); v.y = 0.0; v = v.normalized()
		var angle := rad_to_deg(acos(clampf((-global_basis.z).dot(v), -1.0, 1.0)))
		var champ := 62.0 if etat != Etat.POURSUIVRE else 110.0
		if angle < champ or d < 1.8:
			var h := 1.0 if acc else 1.55
			if _libre(_oeil(), pj + Vector3.UP * h) or _libre(_oeil(), pj + Vector3.UP * 0.7): _visible = true
			if _visible:
				var gain := lerpf(3.2, 0.45, clampf(d / portee, 0.0, 1.0)) * (0.6 if angle > 40.0 else 1.0) * (1.3 if vj.length() > 2.5 else 1.0)
				perception = minf(1.2, perception + gain * dt); _vu_pos = pj; _vu_vit = vj
				if perception >= 1.0: _vu_a = _temps
	if not _visible: perception = maxf(0.0, perception - dt * 0.18)
	if etat in [Etat.TITUBER, Etat.CHUTE, Etat.MORT]: return
	if perception >= 1.0 and _visible:
		if not etat in [Etat.POURSUIVRE, Etat.ATTAQUER]: _reperer()
	elif perception > 0.35 and _visible and etat == Etat.ERRER:
		cible = pj; _changer(Etat.ECOUTER); _duree = _rng.randf_range(1.2, 2.2)

func _libre(a: Vector3, b: Vector3) -> bool:
	return get_world_3d().direct_space_state.intersect_ray(PhysicsRayQueryParameters3D.create(a, b, 1)).is_empty()

## Bruit entendu : appelé par get_tree().call_group("infectes", "entendre", position, rayon).
func entendre(position_bruit: Vector3, rayon: float) -> void:
	if etat == Etat.MORT or not ia: return
	var d := global_position.distance_to(position_bruit)
	if d > rayon: return
	if etat in [Etat.POURSUIVRE, Etat.ATTAQUER, Etat.TITUBER, Etat.CHUTE] and _temps - _vu_a < 3.0: return
	# plus c'est loin, moins la direction est précise ; chacun réagit à son rythme
	var flou := d * 0.12
	_bruit_pos = position_bruit + Vector3(_rng.randf_range(-flou, flou), 0, _rng.randf_range(-flou, flou))
	_bruit_dans = _rng.randf_range(0.12, 0.55) + d * 0.006
	perception = minf(0.9, perception + 0.35 * (1.0 - d / rayon) + 0.1)

## Un voisin a repéré le joueur.
func alerter(point: Vector3) -> void:
	if etat == Etat.MORT or not ia: return
	if etat in [Etat.ERRER, Etat.ECOUTER, Etat.CHERCHER] and _alerte_dans < 0.0: _bruit_pos = point; _alerte_dans = _rng.randf_range(0.4, 1.8)

## Envoyé directement vers un point (vague).
func viser(point: Vector3, presse := false) -> void:
	_presse = presse; foyer = point
	cible = point; _vu_pos = point; _etapes = 0; _changer(Etat.CHERCHER); _duree = 90.0

func _delais(dt: float) -> void:
	if _bruit_dans >= 0.0:
		_bruit_dans -= dt
		if _bruit_dans < 0.0 and etat in [Etat.ERRER, Etat.ECOUTER, Etat.CHERCHER, Etat.POURSUIVRE]:
			cible = _bruit_pos
			if etat == Etat.POURSUIVRE: _vu_pos = _bruit_pos
			else: _changer(Etat.ECOUTER); _duree = _rng.randf_range(0.5, 1.3)
	if _alerte_dans >= 0.0:
		_alerte_dans -= dt
		if _alerte_dans < 0.0 and etat in [Etat.ERRER, Etat.ECOUTER, Etat.CHERCHER]:
			_vu_pos = _bruit_pos; cible = _bruit_pos; perception = maxf(perception, 0.7); _etapes = 0; _changer(Etat.CHERCHER); _duree = 22.0
	_repos_frappe = maxf(0.0, _repos_frappe - dt)
	_choc = maxf(0.0, _choc - dt * 14.0)
	_prochaine_voix -= dt
	if _prochaine_voix <= 0.0:
		match etat:
			Etat.POURSUIVRE, Etat.ATTAQUER: _parler(["Growl", "Ghoul"], 0.0, false); _prochaine_voix = _rng.randf_range(1.8, 4.5)
			Etat.ECOUTER, Etat.CHERCHER: _parler(["MoanC", "Ghoul"], -4.0, false); _prochaine_voix = _rng.randf_range(4.0, 9.0)
			_: _parler(["Moan", "MoanB", "MoanC"], -8.0, false); _prochaine_voix = _rng.randf_range(7.0, 22.0)

func _parler(fam: Array, volume: float, urgent: bool) -> void:
	if _dist > 55.0: return
	var s: AudioStream = Effets.de(self).voix(fam, urgent)
	if s == null or DisplayServer.get_name() == "headless": return
	_voix.stream = s; _voix.volume_db = volume; _voix.pitch_scale = _timbre * _rng.randf_range(0.95, 1.05); _voix.play()

func _reperer() -> void:
	_changer(Etat.POURSUIVRE); _vu_a = _temps
	_parler(["Growl", "Ghoul"], 2.0, true); _prochaine_voix = _rng.randf_range(1.5, 3.5)
	for v: Node in get_tree().get_nodes_in_group("infectes"):
		if v != self and v.has_method("alerter") and (v as Node3D).global_position.distance_to(global_position) < 20.0: v.alerter(_vu_pos)

# ------------------------------------------------------------------ décisions

func _changer(e: Etat) -> void:
	if etat == e or etat == Etat.MORT: return
	if etat == Etat.POURSUIVRE and e != Etat.ATTAQUER: _chasseurs.erase(self)
	if e != Etat.ATTAQUER: _frappeurs.erase(self)
	if e == Etat.POURSUIVRE: _chasseurs[self] = true
	if etat == Etat.ATTAQUER and e in [Etat.TITUBER, Etat.CHUTE]: _couper("frappe"); _couper("frappe_haut"); _frappe_t = -1.0
	etat = e; _t = 0.0; _longe = false; _chemin.clear(); _repath = 0.0

func _agir(dt: float) -> void:
	var p := global_position
	match etat:
		Etat.ERRER:
			if _v_voulue > 0.0:
				if _aller(cible, _allure_marche() * 0.85, dt) or _t > _duree: _arreter(); _duree = _t + _rng.randf_range(3.0, 10.0)
			else:
				_arreter()
				if _t > _duree:
					var a := _rng.randf() * TAU; var r := _rng.randf_range(3.0, 9.0)
					cible = foyer + Vector3(cos(a), 0, sin(a)) * r; cible.y = p.y; _t = 0.0; _duree = 16.0; _v_voulue = 0.1; _chemin.clear(); _repath = 0.0
		Etat.ECOUTER:
			_arreter(); _tourner_vers(cible)
			if _t > _duree: _etapes = 0; _changer(Etat.CHERCHER); _duree = _rng.randf_range(16.0, 26.0)
		Etat.CHERCHER:
			if _v_voulue > 0.0 or _t < 0.05 or _etapes == 0:
				if _aller(cible, (2.7 * _variante * _boiterie() if _presse else _allure_marche() * (1.35 if _etapes == 0 else 1.0)), dt, 1.2): _presse = false; _arreter(); _etapes += 1; _repos_frappe = _rng.randf_range(0.8, 2.6)
			elif _repos_frappe <= 0.0:
				if _etapes >= 5 or _t > _duree: foyer = p; _changer(Etat.ERRER); _duree = _rng.randf_range(1.0, 5.0); return
				var a := _rng.randf() * TAU; cible = p.lerp(_vu_pos if _vu_pos != Vector3.ZERO else p, 0.3) + Vector3(cos(a), 0, sin(a)) * _rng.randf_range(2.5, 7.0); _v_voulue = 0.1; _chemin.clear(); _repath = 0.0
			if _t > _duree + 10.0: foyer = p; _changer(Etat.ERRER); _duree = 2.0
		Etat.POURSUIVRE: _poursuivre(dt)
		Etat.ATTAQUER: _attaquer(dt)
		Etat.TITUBER:
			_v_voulue = 0.0; _dir = Vector3.ZERO
			if _t > _duree: _couper("choc"); _reprendre()
		Etat.CHUTE: _a_terre(dt)

func _reprendre() -> void:
	if _temps - _vu_a < 12.0 or perception > 0.6: _changer(Etat.POURSUIVRE); _vu_a = maxf(_vu_a, _temps - 1.0)
	else: _etapes = 0; _changer(Etat.CHERCHER); _duree = 20.0

func _allure_marche() -> float: return 0.80 * _variante * _boiterie()
func _boiterie() -> float: return clampf(1.0 - maxf(blessures.jambe_g, blessures.jambe_d) / 70.0, 0.42, 1.0)

func _poursuivre(dt: float) -> void:
	if not is_instance_valid(joueur): _changer(Etat.ERRER); return
	var p := global_position; var pj := joueur.global_position
	var depuis := _temps - _vu_a
	if depuis > 1.2: # perdu de vue : dernier endroit connu, prolongé dans le sens de sa fuite
		var but := _vu_pos + _vu_vit.limit_length(3.0) * 1.2
		if _aller(but, _vitesse_chasse(p.distance_to(but)), dt, 1.0) or depuis > 9.0:
			cible = _vu_pos + _vu_vit.limit_length(4.0) * 2.0; _etapes = 0; perception = 0.5; _changer(Etat.CHERCHER); _duree = _rng.randf_range(14.0, 24.0)
		return
	var ec := pj - p; var d := Vector2(ec.x, ec.z).length()
	if d < 1.45 and absf(ec.y) < 1.4 and _repos_frappe <= 0.0 and _peut_frapper(): _frapper(d); return
	# encerclement : chacun vise une place autour du joueur, de plus en plus serrée
	var but := pj
	var nb := _chasseurs.size()
	if nb > 1 and d > 1.6:
		var moi := atan2(p.x - pj.x, p.z - pj.z); var pousse := 0.0
		for o: Node3D in _chasseurs.keys():
			if not is_instance_valid(o): _chasseurs.erase(o); continue
			if o == self: continue
			var lui := atan2(o.global_position.x - pj.x, o.global_position.z - pj.z); var e := wrapf(moi - lui, -PI, PI)
			if absf(e) < 0.9: pousse += (signf(e) if e != 0.0 else _cote) * (0.9 - absf(e))
		var ouv := clampf(pousse, -1.0, 1.0) * clampf((d - 1.2) / 6.0, 0.15, 0.85)
		var r := clampf(d * 0.35, 1.0, 5.0)
		but = pj + Vector3(sin(moi + ouv), 0, cos(moi + ouv)) * r
	var garde := 1.15
	if not _peut_frapper() or _repos_frappe > 0.0: garde = 2.1 if not _peut_frapper() else 1.15
	if d < garde: _arreter(); _tourner_vers(pj); return
	if d < 3.0 and _libre(p + Vector3.UP * 0.6, pj + Vector3.UP * 0.6): but = pj if nb <= 1 else but.lerp(pj, 0.5)
	_aller(but, _vitesse_chasse(d), dt, 0.3)

func _vitesse_chasse(d: float) -> float:
	var v := vitesse_course * _variante * (1.0 if modele != "Hazmat" else 0.8)
	# élan irrégulier : de loin il trotte, de près il se jette
	if d > 18.0: v *= 0.86
	return v * _boiterie() if _boiterie() > 0.75 else minf(v * _boiterie(), 1.1)

func _peut_frapper() -> bool:
	for k: Node3D in _frappeurs.keys(): if not is_instance_valid(k): _frappeurs.erase(k)
	return _frappeurs.has(self) or _frappeurs.size() < 2

func _frapper(_d: float) -> void:
	_changer(Etat.ATTAQUER); _frappeurs[self] = true; _frappe_t = 0.0; _frappe_faite = false
	var haut := _v > 1.2
	_jouer("frappe_haut" if haut else "frappe", 1.55 * _variante)
	_parler(["Growl"], 1.0, true)

func _attaquer(_dt: float) -> void:
	var v := 1.55 * _variante; _frappe_t += _dt
	if not is_instance_valid(joueur): _changer(Etat.ERRER); return
	var pj := joueur.global_position; var ec := pj - global_position; ec.y = 0.0; var d := ec.length()
	_tourner_vers(pj)
	# petit élan pendant l'armement du coup
	if _frappe_t * v < 0.95 and d > 1.05: _dir = ec.normalized(); _v_voulue = minf(1.3, (d - 0.9) * 2.0)
	else: _arreter()
	if not _frappe_faite and _frappe_t * v >= 1.03:
		_frappe_faite = true
		var face := (-global_basis.z).dot(ec.normalized()) if d > 0.1 else 1.0
		if d < 1.75 and face > 0.55 and absf(pj.y - global_position.y) < 1.5 and _libre(global_position + Vector3.UP * 1.2, pj + Vector3.UP * 1.2):
			frappes_portees += 1
			var f := degats * (0.6 if maxf(blessures.bras_g, blessures.bras_d) > 25.0 else 1.0) * _rng.randf_range(0.85, 1.15)
			if joueur.has_method("toucher"): joueur.toucher(f, pj + Vector3.UP * 1.3 - ec.normalized() * 0.25, ec.normalized(), "", 5.0)
			Effets.de(self).bruit("Splat", pj + Vector3.UP * 1.2, -4.0, 0.9, [3, 5])
	if _frappe_t * v > 1.85:
		_couper("frappe"); _couper("frappe_haut"); _frappe_t = -1.0; _repos_frappe = _rng.randf_range(0.25, 1.1); _vu_a = maxf(_vu_a, _temps - 0.5); _changer(Etat.POURSUIVRE)

func _a_terre(_dt: float) -> void:
	_v_voulue = 0.0; _dir = Vector3.ZERO
	match _chute_etape:
		0: # tombe en avant
			if _t > 0.9: posture.debout = move_toward(posture.debout, 0.0, _dt * 3.0)
			if _t > 1.95: _chute_etape = 1; _duree = _rng.randf_range(0.6, 2.0); _t = 0.0
		1:
			posture.debout = move_toward(posture.debout, 0.0, _dt * 3.0)
			if _t > _duree: _chute_etape = 2; _t = 0.0; _jouer("leve", 0.95); _parler(["Ghoul", "MoanC"], -2.0, false)
		2:
			if _t > 0.4: _couper("tombe")
			if _t > 1.1: posture.debout = move_toward(posture.debout, 1.0, _dt * 2.0)
			if _t > 1.75: posture.debout = 1.0; _chute_etape = 0; _reprendre()

# ------------------------------------------------------------------ déplacement

func _arreter() -> void: _v_voulue = 0.0; _dir = Vector3.ZERO

func _tourner_vers(p: Vector3) -> void:
	var v := p - global_position
	if Vector2(v.x, v.z).length() > 0.05: _cap = atan2(-v.x, -v.z)

## Avance vers but ; vrai si arrivé.
func _aller(but: Vector3, vitesse: float, dt: float, arrivee := 0.7) -> bool:
	var p := global_position; var v := but - p; v.y = 0.0
	if v.length() < arrivee: return true
	_repath -= dt; _bloque += dt
	if _bloque > 1.4:
		if p.distance_to(_pos_test) < 0.35 and _v > 0.3:
			_cote = -_cote; _repath = 0.0; _chemin.clear(); _echecs += 1; _longe = false
			_degage_d = v.normalized().rotated(Vector3.UP, _cote * minf(1.3 + 0.35 * _echecs, 2.8)); _degage_t = minf(0.6 + 0.25 * _echecs, 1.6)
			if _echecs >= 5: _replacer()
		elif p.distance_to(_pos_test) > 1.2: _echecs = 0
		_pos_test = p; _bloque = 0.0
	if _degage_t > 0.0:
		_degage_t -= dt; _dir = _degage_d; _v_voulue = minf(vitesse, 1.6); _cap = atan2(-_dir.x, -_dir.z); return false
	if _repath <= 0.0: _calculer_chemin(but)
	var d := v.normalized()
	var suit := false
	if _chemin.size() > 1:
		while _ic < _chemin.size() - 1 and Vector2(_chemin[_ic].x - p.x, _chemin[_ic].z - p.z).length() < 0.55: _ic += 1
		var w := _chemin[_ic] - p; w.y = 0.0
		if w.length() > 0.05: d = w.normalized(); suit = true
	d = _eviter(d, v.length(), suit, dt)
	_dir = d; _v_voulue = vitesse; _cap = atan2(-d.x, -d.z)
	return false

## Coincé pour de bon : rejoint le point praticable le plus proche, seulement loin du joueur et hors de l'image.
func _replacer() -> void:
	var cam := get_viewport().get_camera_3d(); var p := global_position
	if _dist < 15.0 or (cam and (cam.is_position_in_frustum(p + Vector3.UP) or cam.is_position_in_frustum(p + Vector3.UP * 1.8))): return
	var carte := get_world_3d().navigation_map
	if NavigationServer3D.map_get_iteration_id(carte) == 0: return
	for k in 6:
		var a := _rng.randf() * TAU; var q := NavigationServer3D.map_get_closest_point(carte, p + Vector3(cos(a), 0, sin(a)) * (1.5 + k * 0.5))
		if q.distance_to(p) > 0.8 and q.distance_to(p) < 6.0 and not (cam and cam.is_position_in_frustum(q + Vector3.UP)): global_position = q + Vector3.UP * 0.1; _echecs = 0; _degage_t = 0.0; return

func _calculer_chemin(but: Vector3) -> void:
	var carte := get_world_3d().navigation_map
	_repath = _rng.randf_range(0.5, 0.9) if etat == Etat.POURSUIVRE and _dist < 25.0 else _rng.randf_range(1.0, 1.8)
	if NavigationServer3D.map_get_iteration_id(carte) == 0 or NavigationServer3D.map_get_regions(carte).is_empty(): _chemin.clear(); return
	var i := Engine.get_physics_frames()
	if i != _chemins_image: _chemins_image = i; _chemins_nb = 0
	if _chemins_nb >= 2: _repath = 0.03 * (1 + _num % 4); return # étalé sur plusieurs images
	_chemins_nb += 1
	var p := global_position
	var c := NavigationServer3D.map_get_path(carte, p, but, true, 1)
	_chemin.clear(); _ic = 1
	if c.size() < 2 or Vector2(c[0].x - p.x, c[0].z - p.z).length() > 1.2: return # hors de la carte : direction locale
	_chemin = c

## Direction locale : écart des voisins, puis obstacles sondés par rayons. Bloqué, il longe l'obstacle d'un côté
## jusqu'à retrouver une voie libre plus proche du but ; résultat gardé trois images pour rester peu coûteux.
func _eviter(d: Vector3, reste: float, suit: bool, dt: float) -> Vector3:
	_garde_dir -= dt
	if _garde_dir > 0.0 and _dir != Vector3.ZERO: return _dir
	_garde_dir = 0.045
	var p := global_position; var ecart := Vector3.ZERO
	for o: Node3D in get_tree().get_nodes_in_group("infectes"):
		if o == self: continue
		var e := p - o.global_position; e.y = 0.0; var l := e.length_squared()
		if l < 2.0 and l > 0.0001: ecart += e / l * 0.55
	var r := (d + ecart.limit_length(0.8)).normalized()
	var port := minf(1.5 + _v * 0.35, reste)
	if port < 0.5: return r
	if _longe:
		_longe_t += 0.045
		if (reste < _longe_d - 0.3 and _passe(d, minf(3.0, reste))) or (suit and _passe(d, port)): _longe = false; return d
		if _longe_t > 14.0: _longe_t = 0.0; _cote = -_cote; _longe_d = reste
		var base := _dir if _dir != Vector3.ZERO else d
		for i in 15:
			var x := base.rotated(Vector3.UP, _cote * (i * 0.35 - 1.6))
			if _passe(x, 1.1): return x
		return base.rotated(Vector3.UP, _cote * 2.8)
	if _passe(r, port): return r
	if suit and _passe(d, minf(port, 0.9)): return d
	for i in range(1, 5): # petit obstacle : simple écart du côté le plus court
		var g := _passe(r.rotated(Vector3.UP, i * 0.35), port); var dr := _passe(r.rotated(Vector3.UP, -i * 0.35), port)
		if g or dr:
			if g != dr: _cote = 1.0 if g else -1.0
			if i <= 2 or suit: return r.rotated(Vector3.UP, _cote * i * 0.35)
			break
	_longe = true; _longe_t = 0.0; _longe_d = reste
	return r.rotated(Vector3.UP, _cote * 1.4)

func _passe(d: Vector3, port: float) -> bool:
	var p := global_position; var lat := d.cross(Vector3.UP) * 0.27; var e := get_world_3d().direct_space_state
	for s: float in [1.0, -1.0]:
		var r := e.intersect_ray(PhysicsRayQueryParameters3D.create(p + lat * s + Vector3.UP * 0.55, p + lat * s + Vector3.UP * (0.55 + 0.25 * port) + d * port, 1))
		if not r.is_empty() and r.normal.y < 0.6: return false
	if is_instance_valid(monde) and monde.has_method("hauteur"):
		var q := p + d * minf(port, 1.4)
		if monde.hauteur(q.x, q.z) < -0.55 and p.y > -0.6: return false # n'entre pas dans le lac
	return true

func _avancer(dt: float) -> void:
	_v = move_toward(_v, _v_voulue, dt * (2.6 if _v_voulue > _v else 4.5))
	var e := wrapf(_cap - rotation.y, -PI, PI); var vt := 5.2 if etat in [Etat.POURSUIVRE, Etat.ATTAQUER] else 2.4
	if etat in [Etat.TITUBER, Etat.CHUTE]: vt = 0.0
	rotation.y += clampf(e * 6.0, -vt, vt) * dt
	_recul = _recul.move_toward(Vector3.ZERO, dt * 5.5)
	var face := -global_basis.z
	# avance surtout dans le sens du corps, jamais en crabe
	var h := face * _pas * clampf(1.0 - absf(e) * 0.75, 0.0, 1.0) + _recul
	if _v < 0.02 and _recul.length() < 0.01 and is_on_floor() and etat != Etat.CHUTE: velocity = Vector3.ZERO; return
	velocity = Vector3(h.x, velocity.y - 9.8 * dt if not is_on_floor() else -1.0, h.z)
	if _enjambe: velocity.y = 1.7; _enjambe = false
	var t := velocity
	if absf(dt - get_physics_process_delta_time()) > 0.001: velocity *= dt / get_physics_process_delta_time() # pas regroupés au loin
	move_and_slide()
	if is_on_wall() and _v > 0.3 and etat != Etat.CHUTE: # tronc couché, marche, muret bas : monte dessus
		var g := global_transform; var av := face * 0.22
		_enjambe = test_move(g, av) and not test_move(g, Vector3.UP * 0.6) and not test_move(g.translated(Vector3.UP * 0.6), av)
	velocity = Vector3(t.x, velocity.y if absf(dt - get_physics_process_delta_time()) < 0.001 else (0.0 if is_on_floor() else t.y), t.z)
	# à terre, le corps épouse la pente
	var n := get_floor_normal() if is_on_floor() and etat == Etat.CHUTE else Vector3.UP
	_incl = _incl.lerp(global_basis.inverse() * n if etat == Etat.CHUTE else Vector3.UP, 1.0 - exp(-dt * 4.0)).normalized()
	($Modele as Node3D).basis = Basis(Quaternion(Vector3.UP, _incl)) if _incl.y < 0.9999 else Basis.IDENTITY

# ------------------------------------------------------------------ blessures

func _zone_proche(point: Vector3) -> String:
	var m := 1e9; var r := "Torso"
	for os: String in zones:
		var d: float = (zones[os].get_child(0) as Node3D).global_position.distance_to(point)
		if d < m: m = d; r = os
	return r

## Dégâts : os vide = zone la plus proche du point.
func toucher(degats_recus: float, point: Vector3, direction: Vector3, os: String, force: float) -> void:
	if os == "" or not zones.has(os): os = _zone_proche(point)
	var dir := direction.normalized() if direction.length() > 0.01 else -global_basis.z
	_marquer(point, os, dir)
	var eff := Effets.de(self); eff.gerbe(point, dir, force)
	var part := Corps.partie(os)
	eff.bruit("Splat", point, 2.0 if part == "tete" else -3.0, 1.0, [3, 4, 5, 7, 8] if part != "tete" else [1, 6])
	if etat == Etat.MORT: _pousser_corps(os, point, dir, force); return
	var d := degats_recus * Corps.facteur(os)
	sante -= d; blessures[part] += degats_recus
	if sante <= 0.0: _mourir(os, point, dir, force); return
	# recul local : l'os touché part dans le sens de la balle, le reste suit en s'atténuant
	var ax := global_basis.inverse() * Vector3.UP.cross(dir); var i := squelette.find_bone(os); var k := clampf(3.0 + force * 0.45, 3.0, 9.0)
	match part:
		"tete": posture.secouer(squelette.find_bone("Neck"), ax * k * 0.8); posture.secouer(i, ax * k * 0.8); posture.secouer(squelette.find_bone("Torso"), ax * k * 0.35)
		"tronc":
			var cote := signf((global_basis.inverse() * (point - global_position)).x); var vr := Vector3.UP * -cote * signf((global_basis.inverse() * dir).z) * k * 0.45
			posture.secouer(squelette.find_bone("Torso"), ax * k * 0.55 + vr); posture.secouer(squelette.find_bone("Spine1_012"), ax * k * 0.4 + vr * 0.5); posture.secouer(squelette.find_bone("Neck"), -ax * k * 0.4)
		"bras_g", "bras_d":
			# le bras pend : sens inverse autour de l'épaule
			posture.secouer(squelette.find_bone("UpperArm.L" if part == "bras_g" else "UpperArm.R"), -ax * k * 1.1); posture.secouer(squelette.find_bone("Torso"), Vector3.UP * (1.0 if part == "bras_g" else -1.0) * k * 0.35 * signf((global_basis.inverse() * dir).z + 0.01))
		_: posture.secouer(squelette.find_bone("Spine1_012"), Vector3.BACK * (1.0 if part == "jambe_g" else -1.0) * k * 0.45 + ax * -k * 0.25)
	_recul += Vector3(dir.x, 0, dir.z) * clampf(force * 0.05, 0.1, 1.2)
	_v *= 0.45; _choc += d
	# il sait d'où ça vient
	_vu_pos = joueur.global_position if is_instance_valid(joueur) else point - dir * 8.0
	perception = maxf(perception, 0.9)
	if ia and is_instance_valid(joueur) and global_position.distance_to(_vu_pos) < 60.0: _vu_a = _temps
	if part.begins_with("jambe") and blessures[part] >= 30.0 and not _tombes.has(part) and etat != Etat.CHUTE:
		_tombes[part] = true; _changer(Etat.CHUTE); _chute_etape = 0; _jouer("tombe", 1.0); _parler(["Ghoul"], 0.0, true)
	elif etat != Etat.CHUTE:
		if _choc >= 34.0 or (part == "tete" and d > 25.0): _choc = 0.0; _changer(Etat.TITUBER); _t = 0.0; _duree = _rng.randf_range(0.75, 1.35); _jouer("choc", _rng.randf_range(1.15, 1.5)); _parler(["Ghoul"], 0.0, true)
		elif ia and not etat in [Etat.POURSUIVRE, Etat.ATTAQUER, Etat.TITUBER]: _reperer()

func _marquer(point: Vector3, os: String, dir: Vector3) -> void:
	# point du monde -> pose de repos : la tache reste collée à la peau
	var i := squelette.find_bone(os); var g: Transform3D = zones[os].global_transform
	var local := g.affine_inverse() * point; var c := commun()
	var n: int = _mat.get_shader_parameter("nb_taches") if _mat.get_shader_parameter("nb_taches") != null else 0
	var r := _rng.randf_range(0.055, 0.085)
	for k in 2: # entrée, puis sortie plus large
		var p := c.globales[i] * local
		_taches[n % 14 if n < 14 else _rng.randi() % 14] = Vector4(p.x, p.y, p.z, r); n += 1
		local = g.affine_inverse() * (point + dir * (0.17 if Corps.partie(os) in ["tete", "tronc"] else 0.09)); r *= 1.25
	_mat.set_shader_parameter("taches", _taches); _mat.set_shader_parameter("nb_taches", mini(n, 14))

# ------------------------------------------------------------------ mort et corps

func _mourir(os: String, point: Vector3, dir: Vector3, force: float) -> void:
	_changer(Etat.MORT); etat = Etat.MORT
	_chasseurs.erase(self); _frappeurs.erase(self); remove_from_group("infectes")
	_voix.stop()
	if Corps.partie(os) != "tete": _parler(["MoanB", "Ghoul"], -2.0, true)
	# vitesses de chaque os d'après l'animation en cours
	_animer(0.0001); var avant := {}
	for z: String in zones: avant[z] = squelette.get_bone_global_pose(squelette.find_bone(z))
	var pas := 1.0 / 30.0; arbre.advance(pas)
	var vit := {}; var base := squelette.global_transform; var va := Vector3(velocity.x, 0, velocity.z)
	for z: String in zones: vit[z] = va + base.basis * ((squelette.get_bone_global_pose(squelette.find_bone(z)).origin - avant[z].origin) / pas).limit_length(5.0)
	arbre.active = false
	# un pied enfoncé au départ passerait sous le sol : on relève le corps d'autant
	var enf := 0.0; var esp := get_world_3d().direct_space_state
	for z: String in ["LeftFoot_04", "RightFoot_08"]:
		var p: Vector3 = (zones[z].get_child(0) as Node3D).global_position; var r := esp.intersect_ray(PhysicsRayQueryParameters3D.create(p + Vector3.UP * 0.4, p - Vector3.UP * 0.05, 1))
		if not r.is_empty(): enf = maxf(enf, r.position.y + 0.045 - p.y)
	squelette.position.y += minf(enf, 0.15)
	($Capsule as CollisionShape3D).set_deferred("disabled", true); collision_mask = 0
	posture.mou = true; squelette.move_child(simulateur, posture.get_index())
	squelette.modifier_callback_mode_process = Skeleton3D.MODIFIER_CALLBACK_MODE_PROCESS_IDLE
	maillage.extra_cull_margin = 4.0
	for z: String in zones:
		var b: PhysicalBone3D = zones[z]; b.collision_layer = 8; b.collision_mask = 1 | 8
		PhysicsServer3D.body_set_enable_continuous_collision_detection(b.get_rid(), true)
	_basculer(os, dir, va, vit)
	simulateur.physical_bones_start_simulation()
	for z: String in zones: zones[z].linear_velocity = vit[z]
	_pousser_corps(os, point, dir, force)
	create_tween().tween_method(func(x: float) -> void: _mat.set_shader_parameter("regard", x), 1.0, 0.0, 1.5)
	tue.emit()

## Le corps bascule d'un bloc autour de ses pieds, dans le sens de sa course ou de la balle, genoux encore raides un court instant.
func _basculer(os: String, dir: Vector3, va: Vector3, vit: Dictionary) -> void:
	var pied: Vector3 = (zones["LeftFoot_04"].global_position + zones["RightFoot_08"].global_position) * 0.5
	var sens := Vector3(dir.x, 0, dir.z).normalized() * (0.7 if Corps.partie(os).begins_with("jambe") else 1.4) + va
	if sens.length() < 0.2: sens = -global_basis.z
	var tour := Vector3.UP.cross(sens.normalized()) * 1.0
	for z: String in zones: vit[z] += tour.cross(zones[z].global_position - pied)
	_genoux.clear()
	for l: Array in [["LeftUpLeg_02", "LeftLeg_03", "LeftFoot_04"], ["RightUpLeg_06", "RightLeg_07", "RightFoot_08"]]:
		var a: Vector3 = zones[l[0]].global_position; var b: Vector3 = zones[l[1]].global_position; var c: Vector3 = zones[l[2]].global_position
		var g := minf(maxf(rad_to_deg((b - a).angle_to(c - b)) + 6.0, 22.0), Corps.ZONES[l[1]][7]); _genoux[l[1]] = g
		zones[l[1]].set("joint_constraints/angular_limit_upper", g)

func _relacher_genoux() -> void:
	var x := smoothstep(0.45, 1.1, _mort_t)
	for z: String in _genoux: zones[z].set("joint_constraints/angular_limit_upper", lerpf(_genoux[z], Corps.ZONES[z][7], x))
	if x >= 1.0: _genoux.clear()

func _pousser_corps(os: String, point: Vector3, dir: Vector3, force: float) -> void:
	if corps_fige: _degeler()
	var b: PhysicalBone3D = zones[os]; var j := clampf(force, 1.0, 40.0) * 1.6
	# l'os touché encaisse le choc sans dépasser une vitesse crédible, le reste passe dans le tronc
	var local := minf(j, b.mass * 4.5)
	b.apply_impulse(dir * local, point - b.global_position)
	(zones["Torso"] as PhysicalBone3D).apply_central_impulse(dir * minf(j - local, 40.0) + dir * minf(j * 0.35, 14.0))
	_calme = 0.0

func _degeler() -> void:
	corps_fige = false; _mort_t = 0.5
	squelette.modifier_callback_mode_process = Skeleton3D.MODIFIER_CALLBACK_MODE_PROCESS_IDLE
	for z: String in zones: zones[z].angular_damp = 1.2
	posture.mou = true; simulateur.physical_bones_start_simulation()

func _suivre_corps(dt: float) -> void:
	_mort_t += dt
	if corps_fige:
		if (Engine.get_physics_frames() + _num) % 30 == 0: _disparaitre_si_oublie()
		return
	if not _genoux.is_empty(): _relacher_genoux()
	# le corps s'amollit puis se pose : l'amortissement monte avec le temps
	var am := 1.2 if _mort_t < 1.2 else minf(1.2 + (_mort_t - 1.2) * 2.2, 9.0)
	var vmax := 0.0
	for z: String in zones:
		var b: PhysicalBone3D = zones[z]; b.angular_damp = am; b.linear_damp = 0.08 if _mort_t < 1.6 else minf(0.08 + (_mort_t - 1.6) * 0.8, 3.0)
		vmax = maxf(vmax, maxf(b.linear_velocity.length(), b.angular_velocity.length() * 0.12))
	# filet de sécurité : un os passé sous une surface mince est ramené doucement dessus (quatre rayons par image)
	var e := get_world_3d().direct_space_state; var noms := zones.keys()
	for k in 4:
		var b: PhysicalBone3D = zones[noms[(_i_filet + k) % noms.size()]]; var p: Vector3 = (b.get_child(0) as Node3D).global_position; var r: float = Corps.ZONES[b.os][2]
		var h := e.intersect_ray(PhysicsRayQueryParameters3D.create(p + Vector3.UP * 0.35, p - Vector3.UP * r * 0.3, 1))
		if not h.is_empty() and h.normal.y > 0.3: b.linear_velocity = Vector3(b.linear_velocity.x * 0.7, maxf(b.linear_velocity.y, (h.position.y - p.y + r) * 14.0), b.linear_velocity.z * 0.7)
	_i_filet += 4
	_calme = _calme + dt if vmax < 0.06 else 0.0
	if (_mort_t > 1.5 and _calme > 0.4) or _mort_t > 9.0: _figer()

func _figer() -> void:
	# pose finale recopiée, physique arrêtée : le corps ne coûte plus rien et ne tremble jamais
	var poses: Array[Transform3D] = []; squelette.advance(0.0)
	var inv := squelette.global_transform.affine_inverse(); var c := commun()
	var glob: Array[Transform3D] = []; glob.resize(c.noms.size())
	for i in c.noms.size():
		var loc := squelette.get_bone_pose(i); var os := c.noms[i]
		if posture.entre.has(i): loc = c.repos[i]
		var g := loc if c.parents[i] < 0 else glob[c.parents[i]] * loc
		if zones.has(os):
			var gz: Transform3D = inv * (zones[os] as Node3D).global_transform
			g = Transform3D(gz.basis.orthonormalized(), gz.origin if os == "Hips" else (glob[c.parents[i]] * c.repos[i].origin))
		glob[i] = g; poses.append(g if c.parents[i] < 0 else glob[c.parents[i]].affine_inverse() * g)
	for i in poses.size(): squelette.set_bone_pose(i, poses[i])
	posture.mou = false; posture.active = false; simulateur.physical_bones_stop_simulation()
	for i in poses.size(): squelette.set_bone_pose(i, poses[i])
	squelette.modifier_callback_mode_process = Skeleton3D.MODIFIER_CALLBACK_MODE_PROCESS_MANUAL
	squelette.advance(0.0)
	corps_fige = true
	if _mat.get_shader_parameter("sechage") == null or _mat.get_shader_parameter("sechage") == 0.0:
		var t: Vector3 = (zones["Torso"] as Node3D).global_position
		Effets.de(self).flaque(t, _rng.randf_range(0.9, 1.3))
		_mat.set_shader_parameter("sechage", 0.15)

@export var duree_corps := 45.0
func _disparaitre_si_oublie() -> void:
	if _mort_t < duree_corps: return
	var cam := get_viewport().get_camera_3d(); var p: Vector3 = (zones["Hips"] as Node3D).global_position
	if cam == null or (cam.global_position.distance_to(p) > 14.0 and not cam.is_position_in_frustum(p)): queue_free()

func _exit_tree() -> void: _chasseurs.erase(self); _frappeurs.erase(self)

func nom_etat() -> String: return NOMS_ETAT[etat]
