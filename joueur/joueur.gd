class_name Joueur
extends CharacterBody3D
## Joueur à la première personne : déplacement, santé, tir, interaction. Voir CONTRAT.md pour les interfaces.

signal mort
signal reapparu
signal sante_changee(valeur: float)

const MARCHE := 2.9
const COURSE := 5.5
const ACCROUPI := 1.45
const VISEE := 1.7
const NAGE := 1.7
const SAUT := 4.3
const GRAVITE := 11.5
const HAUT_DEBOUT := 1.78
const HAUT_ACCROUPI := 1.12
const HAUT_MARCHE := 0.38          ## hauteur de marche franchie sans sauter
const PORTEE_ACTION := 2.5
const COUCHES_TIR := 1 | 4 | 8 | 16 | 512 | 1024          # dont bois, tuiles, fenêtres (512) et débris (1024)

@export var champ := 66.0                    ## champ vertical de la caméra, en degrés
@export var reapparition_auto := true
@export var delai_reapparition := 4.5
@export var souris := 0.0021
@export var retenir_reglages := true         ## faux dans les essais : user://reglages.cfg reste intact

var sante := 100.0
var endurance := 100.0
var vivant := true
var objet := 0
var munitions: Array[int] = [30, 8, 2, 0]
var reserves: Array[int] = [90, 40, 20, 0]
var lampe_allumee := false
var sensibilite := 1.0
var inverser_y := false
var vibrations := true
var visee := 0.0
var en_nage := false
var accroupi := false
var en_course := false
var actif := true: set = _regler_actif

var tete: Node3D
var camera: Camera3D
var vue: VueArme
var effets: EffetsTir
var interface: InterfaceJoueur
var sac: SacJoueur
var auto_qualite: bool:                      ## réglage « Qualité automatique » du menu pause
	get: return interface.auto_qualite if interface else true
	set(v):
		if interface: interface.auto_qualite = v; interface._relire()

var _forme: CylinderShape3D
var _col: CollisionShape3D
var _lacet := 0.0
var _tangage := 0.0
var _recul_cam := Vector2.ZERO              # recul restant à appliquer (haut, côté)
var _recul_rendu := Vector2.ZERO            # part qui redescend toute seule
var _oeil := HAUT_DEBOUT - 0.12
var _marche_douce := 0.0
var _p_avant := Vector3.ZERO
var _p_apres := Vector3.ZERO
var _phase := 0.0
var _allure := 0.0
var _secousse := 0.0
var _bruit := 0.0
var _penche := 0.0
var _atterri := 0.0
var _atterri_v := 0.0
var _colle := false
var _air := 0.0
var _vy_chute := 0.0
var _saut_memo := 0.0
var _essouffle := false
var _regen := 0.0
var _regard := Vector2.ZERO                 # vitesse de regard (rad/s), pour l'inertie de l'arme
var _souris := Vector2.ZERO
var _bord_stick := 0.0
var _prochain_tir := 0.0
var _demi_auto := false
var _chaleur := 0.0
var _tirs := 0
var _reste_tir := false
var _cible_action: Node
var _depart := Transform3D.IDENTITY
var _monde: Node
var _t_mort := 0.0
var _bascule_course := false
var _coeur: AudioStreamPlayer
var _son_arme: Array[AudioStreamPlayer] = []
var _i_son := 0
var _spot: SpotLight3D
var _halo: OmniLight3D
var _lueur: OmniLight3D
var _lueur_arme: OmniLight3D       # même éclair, pour les bras et l'arme seulement
var _exclus: Array[RID] = []
var _mur := 0.0
var _reprise := 0.0                # court délai après la fermeture du sac : rond ne fait pas s'accroupir
var _relacher_tir := false
var _soin_id := ""
var _feu_main: OmniLight3D

# ---------------------------------------------------------------- montage

func _ready() -> void:
	add_to_group("joueur")
	EntreesJoueur.installer()
	physics_interpolation_mode = Node.PHYSICS_INTERPOLATION_MODE_OFF
	collision_layer = 2; collision_mask = 1 | 4 | 16
	floor_max_angle = deg_to_rad(47.0); floor_snap_length = 0.42; floor_stop_on_slope = true; max_slides = 5
	_col = $Forme; _forme = (_col.shape as CylinderShape3D).duplicate(); _col.shape = _forme
	tete = $Tete; camera = %Camera; tete.top_level = true
	camera.fov = champ; camera.near = 0.045; camera.far = 3000.0
	vue = VueArme.new(); vue.name = "VueArme"; camera.add_child(vue); vue.evenement.connect(_evenement_arme)
	effets = EffetsTir.new(); effets.name = "Effets"; add_child(effets)
	sac = SacJoueur.new(self)
	interface = InterfaceJoueur.new(); interface.name = "Interface"; interface.joueur = self; add_child(interface)
	_spot = SpotLight3D.new(); _spot.light_color = Color(1.0, 0.955, 0.87); _spot.light_energy = 60.0; _spot.spot_range = 48.0; _spot.spot_angle = 31.0; _spot.spot_angle_attenuation = 0.35; _spot.spot_attenuation = 1.0; _spot.light_cull_mask = 0xFFFFD; _spot.light_projector = load("res://joueur/textures/faisceau.png"); _spot.shadow_enabled = true; _spot.shadow_bias = 0.04; _spot.light_size = 0.02; _spot.light_volumetric_fog_energy = 0.6; _spot.visible = false; _spot.top_level = true; add_child(_spot)
	_halo = OmniLight3D.new(); _halo.light_color = _spot.light_color; _halo.light_energy = 0.22; _halo.omni_range = 5.0; _halo.light_specular = 0.0; _halo.visible = false; _halo.top_level = true; add_child(_halo)
	_lueur = OmniLight3D.new(); _lueur.light_color = Color(1.0, 0.68, 0.36); _lueur.omni_range = 13.0; _lueur.omni_attenuation = 1.3; _lueur.light_energy = 0.0; _lueur.visible = false; _lueur.top_level = true; _lueur.light_volumetric_fog_energy = 0.6; add_child(_lueur)
	_lueur.light_cull_mask = 0xFFFFD; _lueur_arme = OmniLight3D.new(); _lueur_arme.light_color = _lueur.light_color; _lueur_arme.omni_range = 1.6; _lueur_arme.light_specular = 0.25; _lueur_arme.light_cull_mask = 2; _lueur_arme.visible = false; camera.add_child(_lueur_arme); _lueur_arme.position = Vector3(-0.05, 0.22, -0.75)
	for i in 5: var a := AudioStreamPlayer.new(); a.max_polyphony = 3; add_child(a); _son_arme.append(a)
	_coeur = AudioStreamPlayer.new(); _coeur.stream = SonsJoueur.lot("body/HeartFast", 0.0, 0.0); _coeur.volume_db = -60.0; add_child(_coeur)
	_feu_main = OmniLight3D.new(); _feu_main.light_color = Color(1.0, 0.55, 0.2); _feu_main.omni_range = 4.5; _feu_main.light_energy = 0.0; _feu_main.visible = false; camera.add_child(_feu_main); _feu_main.position = Vector3(0.13, 0.03, -0.50)
	_exclus = [get_rid()]; _depart = global_transform; _lacet = rotation.y
	_p_avant = global_position; _p_apres = global_position
	_placer_tete(0.0, 1.0)
	_charger_reglages()
	if DisplayServer.get_name() != "headless": Input.mouse_mode = Input.MOUSE_MODE_CAPTURED
	Input.joy_connection_changed.connect(func(_i: int, ok: bool) -> void: if not ok and actif and vivant: interface.ouvrir_pause())
	_regler_actif(actif)

func _regler_actif(v: bool) -> void:
	actif = v
	if not is_node_ready(): return
	interface.visible = v; vue.masquee = not v or not vivant; vue.visible = not vue.masquee
	if v: camera.make_current()
	elif camera.current: camera.clear_current(false)
	if not v: interface.sac.fermer(); vue.liberer_mains(true); _soin_id = ""; velocity.x = 0.0; velocity.z = 0.0; _souris = Vector2.ZERO; visee = 0.0; _reste_tir = false; en_course = false
	_maj_lampe()

func monde() -> Node:
	if _monde == null or not is_instance_valid(_monde):
		_monde = get_tree().get_first_node_in_group("monde")
		if _monde == null and get_parent() and get_parent().has_node("Monde"): _monde = get_parent().get_node("Monde")
	return _monde

func niveau_eau() -> float:
	var m := monde()
	if m == null: return -INF
	var e: Variant = m.get("EAU"); return float(e) if e != null else 0.0

func _exit_tree() -> void:
	for a in _son_arme: a.stop(); a.stream = null
	if _coeur: _coeur.stop(); _coeur.stream = null
	SonsJoueur.vider(); ObjetsJoueur.vider(); FeuAuSol.vider()

# ---------------------------------------------------------------- entrées

func _unhandled_input(e: InputEvent) -> void:
	EntreesJoueur.noter(e)
	if not actif or not vivant or get_tree().paused: return
	if e is InputEventMouseMotion and (Input.mouse_mode == Input.MOUSE_MODE_CAPTURED): _souris += (e as InputEventMouseMotion).relative
	elif e is InputEventMouseButton and not sac_ouvert() and Input.mouse_mode != Input.MOUSE_MODE_CAPTURED and DisplayServer.get_name() != "headless": Input.mouse_mode = Input.MOUSE_MODE_CAPTURED

func _regarder(dt: float) -> void:
	var zoom := camera.fov / champ; var d := Vector2.ZERO
	d += _souris * souris * sensibilite * zoom; _souris = Vector2.ZERO
	var s := Vector2(Input.get_axis("regarder_gauche", "regarder_droite"), Input.get_axis("regarder_haut", "regarder_bas")); var l := s.length()
	if l > 0.11:
		var n := minf(1.0, (l - 0.11) / 0.85); _bord_stick = move_toward(_bord_stick, 1.0 if n > 0.96 else 0.0, dt * (2.2 if n > 0.96 else 6.0))
		var c := pow(n, 1.9); var frein := 1.0 - 0.42 * _aide_visee()   # le regard ralentit un peu en passant sur un infecté
		d += s / l * c * Vector2(3.3 + 1.7 * _bord_stick * (1.0 - visee), 2.2) * sensibilite * lerpf(1.0, 0.52, visee) * frein * dt
	else: _bord_stick = 0.0
	if inverser_y: d.y = -d.y
	_lacet -= d.x; _tangage = clampf(_tangage - d.y, -1.52, 1.52)
	_regard = _regard.lerp(d / maxf(dt, 0.001), 1.0 - exp(-dt * 25.0))

func _aide_visee() -> float:
	if not EntreesJoueur.manette_active: return 0.0
	var r := 0.0; var av := -camera.global_basis.z
	for n in get_tree().get_nodes_in_group("infectes"):
		var c := n as Node3D
		if c == null: continue
		var v := c.global_position + Vector3.UP * 1.2 - camera.global_position; var di := v.length()
		if di < 0.5 or di > 45.0: continue
		var ecart := av.angle_to(v / di) - atan(0.35 / di); r = maxf(r, 1.0 - smoothstep(0.0, 0.05, ecart))
	return r

# ---------------------------------------------------------------- déplacement (physique)

func _physics_process(dt: float) -> void:
	_p_avant = _p_apres
	var commande := actif and vivant
	var dir := Vector2.ZERO
	var libre := commande and not sac_ouvert() and _reprise <= 0.0   # sac ouvert : on marche encore, rien d'autre
	if commande and not (sac_ouvert() and not EntreesJoueur.manette_active and (Input.is_action_pressed("sac_haut") or Input.is_action_pressed("sac_bas") or Input.is_action_pressed("sac_gauche") or Input.is_action_pressed("sac_droite"))): dir = Input.get_vector("gauche", "droite", "avancer", "reculer")
	var eau := niveau_eau(); var fond := eau - global_position.y   # hauteur d'eau au-dessus des pieds
	en_nage = fond > (1.25 if en_nage else 1.38)
	if libre:
		if Input.is_action_just_pressed("accroupir"): accroupi = not accroupi
		if Input.is_action_just_pressed("sauter"): _saut_memo = 0.14
		if Input.is_action_just_pressed("courir"): _bascule_course = true
	if en_nage: accroupi = false
	if not Input.is_action_pressed("courir") and (dir.length() < 0.5 or dir.y > -0.3): _bascule_course = false
	# L3 : un appui suffit tant qu'on avance ; clavier : maintenir
	var veut := libre and vue.mode != "soin" and dir.y < -0.35 and dir.length() > 0.6 and (Input.is_action_pressed("courir") or (_bascule_course and EntreesJoueur.manette_active))
	if veut and accroupi and _place_debout(): accroupi = false
	if _essouffle and endurance > 28.0: _essouffle = false
	en_course = veut and not _essouffle and not accroupi and visee < 0.3 and not Input.is_action_pressed("viser") and not en_nage and fond < 0.7 and not vue.recharge_en_cours() and _prochain_tir <= 0.0
	if en_course and velocity.length() > MARCHE * 0.6:
		endurance = maxf(0.0, endurance - 9.5 * dt); _regen = 0.9
		if endurance <= 0.0: _essouffle = true
	else:
		_regen -= dt
		if _regen <= 0.0: endurance = minf(100.0, endurance + (17.0 if velocity.length() < 1.0 else 11.0) * dt)
	_hauteur_corps(dt)
	var v_max := COURSE if en_course else (ACCROUPI if accroupi else MARCHE)
	v_max = lerpf(v_max, minf(v_max, VISEE), visee) * (1.0 - 0.45 * smoothstep(0.25, 1.2, fond)) * (0.93 if objet != 3 and objet != 1 else 1.0)
	if dir.y > 0.1: v_max *= 0.78
	if vue.mode == "soin" or sac_ouvert(): v_max *= 0.7
	var plan := Basis(Vector3.UP, _lacet); var but := plan * Vector3(dir.x, 0.0, dir.y) * v_max; var au_sol := is_on_floor() or _colle
	if en_nage: _nager(dt, dir, fond)
	else:
		if au_sol:
			var pente := get_floor_normal() if is_on_floor() else Vector3.UP; var montee := -but.normalized().dot(Vector3(pente.x, 0, pente.z)) if but.length() > 0.1 else 0.0
			but *= 1.0 - clampf(montee, -0.12, 0.6) * 0.62
			# inertie : on met environ 0,2 s à partir et un peu moins à s'arrêter
			var h := Vector3(velocity.x, 0, velocity.z); var k := 9.5 if but.length() > h.length() else 11.5
			h = h.lerp(but, 1.0 - exp(-k * dt)); h = h.move_toward(but, dt * 1.6); velocity.x = h.x; velocity.z = h.z
			if _saut_memo > 0.0 and commande:
				if accroupi: accroupi = not _place_debout(); _saut_memo = 0.0
				elif endurance > 6.0: velocity.y = SAUT; endurance -= 6.0; _regen = 0.7; _saut_memo = 0.0; _son_pas(0.8); vue.choc(Vector3(0, -0.12, 0))
		else:
			velocity.x = lerpf(velocity.x, but.x, 1.0 - exp(-1.6 * dt)); velocity.z = lerpf(velocity.z, but.z, 1.0 - exp(-1.6 * dt)); velocity.y -= GRAVITE * dt
	_saut_memo -= dt
	if not au_sol: _air += dt; _vy_chute = minf(_vy_chute, velocity.y)
	if au_sol and velocity.y <= 0.0: _monter_marche(dt)
	var v_avant := velocity; var y0 := global_position.y
	move_and_slide(); _colle = false
	if au_sol and not is_on_floor() and velocity.y <= 0.01 and not en_nage:
		# arête d'une marche : le moteur perd le contact une image, on redescend nous-mêmes sur la marche
		var y := _sol_dessous(); if y > -INF: _colle = true; global_position.y = y + 0.001; velocity.y = 0.0
	if (is_on_floor() or _colle) and au_sol and velocity.y <= 0.01: var dy := global_position.y - y0; if absf(dy) > 0.05 and absf(dy) < HAUT_MARCHE + 0.05 and (_colle or get_floor_normal().y > 0.96): _marche_douce -= dy
	if is_on_floor() and not au_sol: _atterrir()
	for i in get_slide_collision_count():
		var c := get_slide_collision(i); var rb := c.get_collider() as RigidBody3D
		if rb and not rb.freeze: rb.apply_impulse(-c.get_normal() * clampf(v_avant.length() * 6.0, 0.0, 26.0) * minf(1.0, rb.mass / 20.0), c.get_position() - rb.global_position)
	_pas(dt, fond); _p_apres = global_position
	if global_position.y < -80.0: teleporter(_depart)
	if vivant: _vie(dt)

func _nager(dt: float, dir: Vector2, fond: float) -> void:
	var v := camera.global_basis * Vector3(dir.x, 0.0, dir.y) * NAGE
	if Input.is_action_pressed("sauter") and actif: v.y += 1.0
	var flotte := (fond - 1.48) * 3.2; if v.y > 0.0: v.y = minf(v.y, maxf(0.0, fond - 1.36) * 5.0)
	if absf(dir.y) < 0.2 or v.y > -0.3: v.y += clampf(flotte, -1.6, 1.4)
	velocity = velocity.lerp(v, 1.0 - exp(-2.6 * dt)); _air = 0.0; _vy_chute = 0.0

func _hauteur_corps(dt: float) -> void:
	if not accroupi and _forme.height < HAUT_DEBOUT - 0.01 and not _place_debout(): accroupi = true
	var h := move_toward(_forme.height, HAUT_ACCROUPI if accroupi else HAUT_DEBOUT, dt * 3.4)
	if h != _forme.height: _forme.height = h; _col.position.y = h * 0.5
	_oeil = lerpf(_oeil, (HAUT_ACCROUPI if accroupi else HAUT_DEBOUT) - 0.12, 1.0 - exp(-9.0 * dt))

func _place_debout() -> bool:
	if _forme.height > HAUT_DEBOUT - 0.02: return true
	var q := PhysicsShapeQueryParameters3D.new(); var c := CapsuleShape3D.new(); c.radius = _forme.radius - 0.03; c.height = HAUT_DEBOUT - 0.06
	q.shape = c; q.transform = Transform3D(Basis.IDENTITY, global_position + Vector3.UP * (HAUT_DEBOUT * 0.5 + 0.04)); q.collision_mask = 1 | 16; q.exclude = _exclus
	return get_world_3d().direct_space_state.intersect_shape(q, 1).is_empty()

func _monter_marche(dt: float) -> void:
	var h := Vector3(velocity.x, 0, velocity.z)
	if h.length() < 0.25: return
	var pas := h.normalized() * maxf(h.length() * dt, 0.09); var tr := global_transform; var c := KinematicCollision3D.new()
	if not test_move(tr, pas, c): return
	if c.get_normal().y > cos(floor_max_angle) or c.get_collider() is RigidBody3D: return
	var haut := Vector3.UP * HAUT_MARCHE; if test_move(tr, haut, c): haut = c.get_travel()
	if haut.y < 0.05: return
	var t2 := tr.translated(haut)
	if test_move(t2, pas): return
	t2 = t2.translated(pas)
	if not test_move(t2, -haut * 1.02, c): return
	var monte := haut.y + c.get_travel().y
	if monte < 0.03 or c.get_normal(0).y < cos(floor_max_angle): return
	global_position.y += monte + 0.005; _marche_douce -= monte

## Point le plus haut du sol sous les pieds, à moins de floor_snap_length.
func _sol_dessous() -> float:
	var e := get_world_3d().direct_space_state; var y := -INF; var p := global_position
	for d: Vector2 in [Vector2.ZERO, Vector2(0.32, 0), Vector2(-0.32, 0), Vector2(0, 0.32), Vector2(0, -0.32)]:
		var o := p + Vector3(d.x, 0.1, d.y); var h := e.intersect_ray(PhysicsRayQueryParameters3D.create(o, o + Vector3.DOWN * (floor_snap_length + 0.1), collision_mask, _exclus))
		if not h.is_empty() and h.normal.y > 0.68: y = maxf(y, h.position.y)
	return y

func _atterrir() -> void:
	var force := clampf((-_vy_chute - 2.0) / 9.0, 0.0, 1.0)
	if _air > 0.12:
		_atterri_v -= 0.5 + 2.1 * force; vue.choc(Vector3(0, -0.25 - 0.7 * force, 0)); _son_pas(1.0 + force)
		if force > 0.35: secouer(force * 0.35); vibrer(0.3 * force, 0.5 * force, 0.18)
		if _vy_chute < -10.5: toucher((-_vy_chute - 10.5) * 11.0, global_position, Vector3.DOWN, "", 0.0)
	_air = 0.0; _vy_chute = 0.0

func _pas(dt: float, fond: float) -> void:
	var h := Vector2(velocity.x, velocity.z).length(); var sol := is_on_floor() or en_nage
	_allure = lerpf(_allure, (clampf(h / MARCHE, 0.0, 1.0) + clampf((h - MARCHE) / (COURSE - MARCHE), 0.0, 1.0)) if sol else 0.0, 1.0 - exp(-8.0 * dt))
	if not sol or h < 0.25: return
	var foulee := 1.12 if en_course else (0.56 if accroupi else 0.76); if en_nage: foulee = 1.3
	var avant := floori(_phase); _phase += h * dt / foulee
	if floori(_phase) != avant:
		if en_nage: _joue("steps/Water", -10.0, 0.7); _crier(8.0)
		else:
			_son_pas(0.35 if accroupi else (1.0 if en_course else 0.6), fond); _crier(17.0 if en_course else (2.5 if accroupi else 7.0))
			if en_course: _secousse = maxf(_secousse, 0.03)

func matiere_sol() -> String:
	var q := PhysicsRayQueryParameters3D.create(global_position + Vector3.UP * 0.4, global_position + Vector3.DOWN * 0.6, 1 | 16, _exclus); var r := get_world_3d().direct_space_state.intersect_ray(q)
	return matiere_de(r.get("collider"), global_position)

## Matière d'un corps touché : métadonnée du corps ou de ses parents, sinon sol du monde.
func matiere_de(c: Object, p: Vector3) -> String:
	var n := c as Node
	for i in 4:
		if n == null: break
		if n.has_meta("matiere"): return str(n.get_meta("matiere"))
		n = n.get_parent()
	var m := monde(); return str(m.call("matiere", p)) if m and m.has_method("matiere") else "terre"

func _son_pas(force: float, fond := -1.0) -> void:
	var m := "eau" if fond > 0.06 else matiere_sol(); var nom := "steps/Grass"; var ton := 1.0; var db := -13.0
	match m:
		"boue": nom = "steps/Snow"; ton = 0.72; db = -12.0
		"bois": nom = "steps/Stone"; ton = 0.68; db = -10.0
		"pierre": nom = "steps/Stone"; db = -13.0
		"metal": nom = "steps/Stone"; ton = 1.35; db = -11.0
		"eau": nom = "steps/Water"; db = -12.0
	_joue(nom, db + linear_to_db(clampf(force, 0.15, 2.0)), ton)
	if m == "boue" and force > 0.5: _joue("steps/Water", -26.0, 0.8)

func _joue(nom: String, db := 0.0, ton := 1.0) -> void:
	var s := SonsJoueur.lot(nom)
	if s == null: return
	_i_son = (_i_son + 1) % _son_arme.size(); var a := _son_arme[_i_son]; a.stream = s; a.volume_db = db; a.pitch_scale = ton; a.play()

func _crier(rayon: float) -> void: get_tree().call_group("infectes", "entendre", global_position, rayon)

# ---------------------------------------------------------------- image par image

func _process(dt: float) -> void:
	var commande := actif and vivant
	_reprise -= dt; vue.abaisse = 0.55 if sac_ouvert() else 0.0
	if commande and not sac_ouvert(): _regarder(dt)
	else: _regard = Vector2.ZERO; _souris = Vector2.ZERO
	if commande and not sac_ouvert() and _reprise <= 0.0 and Input.is_action_just_pressed("sac"): ouvrir_sac()
	elif sac_ouvert() and Input.is_action_just_pressed("sac"): interface.sac.fermer(); sac_ferme()
	var veut_viser := commande and Input.is_action_pressed("viser") and not vue.recharge_en_cours() and not vue.change_en_cours() and not en_nage and objet != 3 and vue.mode == "" and not sac_ouvert()
	visee = move_toward(visee, 1.0 if veut_viser else 0.0, dt * (4.6 if veut_viser else 5.5)); vue.visee = visee
	_prochain_tir -= dt; _chaleur = move_toward(_chaleur, 0.0, dt * 3.2)
	if commande and not sac_ouvert() and _reprise <= 0.0: _commandes_objets()
	elif sac_ouvert(): vue.presser(0.0); _reste_tir = false
	if en_nage and vue.mode != "": reposer()
	# recul : monte vite, redescend en partie
	var pris := _recul_cam * (1.0 - exp(-dt * 26.0)); _recul_cam -= pris; _tangage = clampf(_tangage + deg_to_rad(pris.x), -1.52, 1.52); _lacet += deg_to_rad(pris.y); _recul_rendu += pris * 0.62
	var rend := _recul_rendu * (1.0 - exp(-dt * 7.0)); if _prochain_tir <= 0.02: _recul_rendu -= rend; _tangage -= deg_to_rad(rend.x); _lacet -= deg_to_rad(rend.y)
	rotation.y = _lacet
	if vivant: _placer_tete(dt, Engine.get_physics_interpolation_fraction())
	else: _tomber(dt)
	_mesurer_mur(dt)
	var vl := Basis(Vector3.UP, _lacet).inverse() * velocity
	vue.maj(dt, {"phase": _phase, "allure": _allure, "course": en_course, "vitesse": vl, "regard": _regard, "mur": _mur, "nage": en_nage, "accroupi": accroupi and visee < 0.5})
	if commande and not sac_ouvert(): _chercher_action()
	elif _cible_action or interface._action.visible: _cible_action = null; interface.action("")
	_lueur_cocktail()
	_maj_lampe()
	if _lueur.visible: _lueur.light_energy -= dt * 520.0; _lueur_arme.light_energy = _lueur.light_energy * 0.045; if _lueur.light_energy <= 0.0: _lueur.visible = false; _lueur_arme.visible = false
	if vivant:
		var bas := 1.0 - smoothstep(12.0, 42.0, sante); _coeur.volume_db = lerpf(-46.0, -7.0, bas)
		if bas > 0.0 and not _coeur.playing: _coeur.play()
		elif bas <= 0.0 and _coeur.playing: _coeur.stop()

func _placer_tete(dt: float, fr: float) -> void:
	_marche_douce = lerpf(_marche_douce, 0.0, 1.0 - exp(-11.0 * dt)); _marche_douce = clampf(_marche_douce, -0.45, 0.45)
	_atterri_v += (-_atterri * 150.0 - _atterri_v * 17.0) * minf(dt, 0.03); _atterri += _atterri_v * minf(dt, 0.03); _atterri = clampf(_atterri, -0.25, 0.1)
	var p := _p_avant.lerp(_p_apres, clampf(fr, 0.0, 1.0)); tete.global_position = p + Vector3.UP * (_oeil + _marche_douce + _atterri)
	var ph := _phase * PI; var am := _allure * lerpf(1.0, 0.3, visee) * (0.7 if accroupi else 1.0)
	var bob := Vector3(sin(ph) * 0.012, -absf(sin(ph)) * 0.022 + 0.011, 0.0) * am
	if en_nage: bob = Vector3(0.0, sin(Time.get_ticks_msec() * 0.0016) * 0.03, 0.0)
	var vl := Basis(Vector3.UP, _lacet).inverse() * velocity; _penche = lerpf(_penche, clampf(-vl.x / MARCHE, -1.6, 1.6) * 0.85 - _regard.x * 0.18, 1.0 - exp(-6.0 * dt))
	_secousse = move_toward(_secousse, 0.0, dt * (0.55 + _secousse * 2.2)); _bruit += dt * 27.0; var q := _secousse * _secousse
	var br := Vector3(sin(_bruit * 1.13) + sin(_bruit * 2.41 + 1.0), sin(_bruit * 1.37 + 2.0) + sin(_bruit * 2.83), sin(_bruit * 0.91 + 4.0) + sin(_bruit * 1.97)) * 0.5 * q
	tete.global_basis = Basis(Vector3.UP, _lacet)
	camera.position = bob + br * 0.03
	camera.rotation = Vector3(_tangage + br.x * 0.06 + absf(sin(ph)) * 0.0022 * am, br.y * 0.05, deg_to_rad(_penche + sin(ph) * 0.24 * am) + br.z * 0.07)
	var v := visee * visee * (3.0 - 2.0 * visee); var f := lerpf(champ, minf(float(vue.fiche().fov_vise), champ), v) + (2.6 * clampf(_allure - 1.0, 0.0, 1.0) * (1.0 - v)); camera.fov = lerpf(camera.fov, f, 1.0 - exp(-dt * 16.0)) if dt > 0.0 else f

func _mesurer_mur(dt: float) -> void:
	var o := camera.global_position; var d := -camera.global_basis.z; var l := [0.98, 0.62, 1.02, 0.5][objet] as float
	var r := get_world_3d().direct_space_state.intersect_ray(PhysicsRayQueryParameters3D.create(o, o + d * l, 1 | 16, _exclus))
	var m := 0.0 if r.is_empty() else clampf((l - o.distance_to(r.position)) / (l * 0.62), 0.0, 1.0)
	_mur = lerpf(_mur, m * (1.0 - 0.75 * visee), 1.0 - exp(-dt * 12.0))

# ---------------------------------------------------------------- objets et tir

func _commandes_objets() -> void:
	if _relacher_tir and not Input.is_action_pressed("tirer"): _relacher_tir = false
	if Input.is_action_just_pressed("soigner"): soin_rapide()
	elif Input.is_action_just_pressed("cocktail"):
		if vue.mode == "cocktail": reposer()
		else: utiliser("cocktail")
	if vue.mode != "" and _commandes_mains(): return
	if Input.is_action_just_pressed("objet_suivant"): changer(wrapi(objet + 1, 0, 4))
	elif Input.is_action_just_pressed("objet_precedent"): changer(wrapi(objet - 1, 0, 4))
	for i in 4: if Input.is_action_just_pressed("objet_%d" % (i + 1)): changer(i)
	if Input.is_action_just_pressed("lampe"): lampe_allumee = not lampe_allumee; _joue("ui/Torch", -8.0); vibrer(0.15, 0.0, 0.05)
	if Input.is_action_just_pressed("recharger"): recharger()
	if Input.is_action_just_pressed("crosse") and not vue.occupee() and endurance > 8.0: vue.coup_de_crosse(); endurance -= 12.0; _regen = 0.8; _joue("Weapons/Swing", -7.0)
	if Input.is_action_just_pressed("interagir") and is_instance_valid(_cible_action): _cible_action.call("interagir", self)
	var presse := Input.is_action_pressed("tirer") and not _relacher_tir; vue.presser(clampf(Input.get_action_strength("tirer") * 1.2, 0.0, 1.0) if presse else 0.0)
	if not presse: _demi_auto = false; _tirs = 0
	if Input.is_action_just_pressed("tirer"): _reste_tir = _prochain_tir > 0.0 and _prochain_tir < 0.12
	if presse or _reste_tir:
		var f := vue.fiche()
		if _prochain_tir <= 0.0 and (f.auto or not _demi_auto) and objet != 3 and not vue.change_en_cours() and not en_nage:
			if vue.recharge_en_cours() or vue.occupee(): return
			_demi_auto = true; _reste_tir = false
			if munitions[objet] > 0: _tirer(f)
			else:
				_joue("Weapons/Empty", -4.0); _prochain_tir = 0.25; vibrer(0.12, 0.0, 0.04)
				if reserves[objet] > 0: recharger()

func changer(i: int) -> void:
	reposer()
	if i == objet and not vue.change_en_cours(): return
	vue.equiper(i, munitions[i] == 0 and i < 3); objet = i; _prochain_tir = 0.0; _joue("Weapons/Swing", -18.0, 0.8); interface.objet_change(); vibrer(0.12, 0.0, 0.05)

func recharger() -> void:
	var f := vue.fiche()
	if objet == 3 or vue.occupee() or munitions[objet] >= int(f.chargeur): return
	if reserves[objet] <= 0: message("Plus de munitions pour %s" % ("le " + str(f.titre).to_lower()), 1.8); return
	vue.recharger(munitions[objet] == 0)

func _evenement_arme(nom: String) -> void:
	var cam := camera.global_transform
	match nom:
		"charge":
			var f := vue.fiche(); var plein := int(f.chargeur) + (1 if objet == 0 and munitions[objet] > 0 else 0)   # fusil d'assaut : une balle reste dans la chambre
			var n := mini(plein - munitions[objet], reserves[objet]); munitions[objet] += n; reserves[objet] -= n; vibrer(0.35, 0.1, 0.06); interface.munitions_changees()
		"coup": _frapper()
		"ejecter_chargeur":
			var p := vue.vers_monde(Vector3(-0.01, -0.12, 0.0), camera)
			if objet == 0: p = cam * Vector3(-0.10, -0.55, -0.40); effets.ejecter(load("res://joueur/modeles/fusil_assaut_chargeur.res"), Transform3D(cam.basis, p), velocity * 0.6 + cam.basis * Vector3(-0.4, -0.6, 0.2), Vector3(0.03, 0.17, 0.07), 0.3)
			elif objet == 1: effets.ejecter((vue._chargeur_pist as MeshInstance3D).mesh, Transform3D(cam.basis * vue.transfo_arme.basis, p), velocity * 0.6 + cam.basis * Vector3(0, -1.2, 0.15), Vector3(0.018, 0.1, 0.028), 0.2)
			_joue("Weapons/Reload", -9.0, 1.1)
		"ejecter_cartouches":
			for k in 2: effets.ejecter(vue.maille_cartouche, Transform3D(cam.basis * vue.transfo_arme.basis * Basis(Vector3.RIGHT, -0.6), vue.vers_monde(Vector3(0.0, 0.075 + 0.02 * k, 0.0), camera)), velocity * 0.7 + cam.basis * Vector3(randf_range(0.2, 0.7), 1.5 + 0.3 * k, 1.1), Vector3(0.02, 0.02, 0.07), 0.03)
			_joue("Weapons/ShotgunPump", -8.0, 1.2)
		"son:chargeur": _joue("Weapons/Reload", -7.0, 1.0); vibrer(0.2, 0.0, 0.05)
		"son:cartouche": _joue("Weapons/Reload", -9.0, 1.35)
		"son:arme": _joue("Weapons/ShotgunPump", -8.0, 1.45); vibrer(0.25, 0.0, 0.05)
		"son:ferme": _joue("Weapons/ShotgunPump", -6.0, 0.95); vibrer(0.4, 0.15, 0.07)
		"son:gaze": _joue_wav("gaze", -9.0, randf_range(0.92, 1.1)); vibrer(0.12, 0.0, 0.05)
		"soin_fini": _soin_fini()
		"cocktail_allume": _joue_wav("embrase", -17.0, 1.9)
		"cocktail_lache": _lacher_cocktail()
		"son:froisse": _joue("Weapons/Swing", -22.0, 0.7)
		"son:sortie": _joue("loot/Search", -20.0, 1.2)

func _tirer(f: Dictionary) -> void:
	munitions[objet] -= 1; _prochain_tir = float(f.cadence); _tirs += 1; vue.canon_leve = munitions[objet]
	var cam := camera.global_transform; var bouge := clampf(Vector2(velocity.x, velocity.z).length() / COURSE, 0.0, 1.0)
	var disp := lerpf(float(f.dispersion) * (1.0 + bouge * 0.9 + (0.0 if is_on_floor() else 1.0) - (0.25 if accroupi else 0.0)), float(f.dispersion_vise) * (1.0 + bouge * 0.8), visee) + _chaleur * lerpf(1.0, 0.3, visee) * (1.0 if f.auto else 0.4)
	_chaleur = minf(2.2, _chaleur + float(f.chauffe))
	var touche := false; var but := cam.origin - cam.basis.z * 120.0
	for i in int(f.plombs):
		var a := randf() * TAU; var r := deg_to_rad(disp) * sqrt(randf()); var d := (cam.basis * Vector3(cos(a) * sin(r), sin(a) * sin(r), -cos(r))).normalized()
		var h := _rayon(cam.origin, d, float(f.portee))
		if h.is_empty(): but = cam.origin + d * 120.0; continue
		but = h.position; touche = _blesser(h, d, float(f.degats) * lerpf(1.0, 0.55, clampf(cam.origin.distance_to(h.position) / float(f.portee), 0.0, 1.0)), float(f.force), int(f.plombs) > 1) or touche
	if touche: interface.touche()
	vue.tir(visee); vue.culasse_ouverte(objet == 1 and munitions[1] == 0)
	var rc: Vector2 = f.recul_cam; _recul_cam += Vector2(rc.x * randf_range(0.85, 1.15), rc.y * randf_range(-1.0, 1.0)) * lerpf(1.0, 0.72, visee) * (0.85 if accroupi else 1.0) * minf(1.35, 0.9 + _tirs * 0.04)
	secouer(0.10 + rc.x * 0.075); vibrer(0.25 + rc.x * 0.2, 0.35 + rc.x * 0.22, 0.07 + rc.x * 0.03)
	var pb := vue.vers_monde(vue.bouche(), camera); var av := -cam.basis.z
	_lueur.global_position = pb + av * 0.12; _lueur.light_energy = 18.0 + 34.0 * float(f.flash); _lueur.visible = true; _lueur_arme.light_energy = _lueur.light_energy * 0.045; _lueur_arme.visible = true
	effets.fumee_canon(pb, av, 0.6 if f.auto else 1.0)
	if f.plombs == 1 and _tirs % 5 == 3: effets.traceur(pb, but)
	if objet != 2:
		var c := cam.basis; effets.ejecter(vue.maille_douille, Transform3D(c * vue.transfo_arme.basis, vue.vers_monde(f.ejection, camera)), velocity + c * Vector3(randf_range(1.7, 2.7), randf_range(1.1, 1.9), randf_range(-0.1, 0.7)), Vector3(0.012, 0.012, 0.038))
	_joue(f.son, f.son_db, 1.0); _crier(float(f.bruit)); interface.munitions_changees()

## Premier corps ou zone touchable sur la trajectoire.
func _rayon(o: Vector3, d: Vector3, l: float) -> Dictionary:
	var e := get_world_3d().direct_space_state; var q := PhysicsRayQueryParameters3D.create(o, o + d * l, COUCHES_TIR, _exclus); var h := e.intersect_ray(q)
	q = PhysicsRayQueryParameters3D.create(o, o + d * l, 4 | 8, _exclus); q.collide_with_bodies = false; q.collide_with_areas = true; var z := e.intersect_ray(q)
	if h.is_empty() or (not z.is_empty() and o.distance_squared_to(z.position) < o.distance_squared_to(h.position)): return z
	return h

func _blesser(h: Dictionary, d: Vector3, degats: float, force: float, leger := false) -> bool:
	var c := h.collider as Node3D; var p: Vector3 = h.position
	if c == null: return false
	var os := str(c.get_meta("os")) if c.has_meta("os") else (str((c as PhysicalBone3D).bone_name) if c is PhysicalBone3D else str(c.name))
	var n: Node = c
	for i in 6:
		if n == null: break
		if n.has_method("toucher"):
			n.call("toucher", degats, p, d, os, force)
			if c is RigidBody3D: (c as RigidBody3D).apply_impulse(d * force * 2.2, p - c.global_position)
			var chair := n.is_in_group("infectes") or (c.has_meta("matiere") and str(c.get_meta("matiere")) == "chair") or (c is CollisionObject3D and ((c as CollisionObject3D).collision_layer & 12) != 0)
			if chair: SonsJoueur.en_place(effets, "Weapons/HitBody", p, -3.0, 1.0, 35.0)
			else: effets.impact(p, h.normal, matiere_de(c, p), c, leger)
			return chair
		n = n.get_parent()
	if c is RigidBody3D: (c as RigidBody3D).apply_impulse(d * force * 2.2, p - c.global_position)
	elif c is PhysicalBone3D: (c as PhysicalBone3D).apply_impulse(d * force, p - c.global_position)
	if (c is CollisionObject3D) and ((c as CollisionObject3D).collision_layer & 12) != 0: SonsJoueur.en_place(effets, "Weapons/HitBody", p, -3.0, 1.0, 35.0)
	else: effets.impact(p, h.normal, matiere_de(c, p), c, leger)
	return false

func _frapper() -> void:
	var cam := camera.global_transform; var av := -cam.basis.z
	for a: Vector2 in [Vector2.ZERO, Vector2(0.18, 0), Vector2(-0.18, 0), Vector2(0, -0.2)]:
		var d := (cam.basis * Vector3(a.x, a.y, -1.0)).normalized(); var h := _rayon(cam.origin, d, 1.75)
		if h.is_empty(): continue
		if _blesser(h, av, 38.0, 45.0): interface.touche()
		secouer(0.35); vibrer(0.6, 0.5, 0.14); vue.choc(Vector3(0, 0.1, 0.4)); _crier(10.0); return

# ---------------------------------------------------------------- lampe

func _maj_lampe() -> void:
	if _spot == null: return
	var on := lampe_allumee and actif and vivant
	vue.montrer_lampe_fixee(true)
	if on != _spot.visible: _spot.visible = on; _halo.visible = on; vue.allumer(on)
	if on:
		var c := camera.global_transform; var o := vue.vers_monde(vue.lampe_avant(), camera); var r := vue.transfo_arme.basis
		# le faisceau suit l'arme mais se règle pour croiser le regard à 9 m
		var croise := (c.origin - c.basis.z * 9.0 - o).normalized(); var d := (c.basis * (r * Vector3.FORWARD)).lerp(croise, 0.75).normalized(); _spot.global_transform = Transform3D(Basis.looking_at(d, c.basis.y), o); _halo.global_position = c.origin + d * 0.7

# ---------------------------------------------------------------- interaction

func _chercher_action() -> void:
	var o := camera.global_position; var d := -camera.global_basis.z; var e := get_world_3d().direct_space_state; _cible_action = null
	var h := e.intersect_ray(PhysicsRayQueryParameters3D.create(o, o + d * PORTEE_ACTION, 1 | 16, _exclus)); _cible_action = _utilisable(h.get("collider"))
	if _cible_action == null:
		# petite tolérance autour du regard pour la manette
		var q := PhysicsShapeQueryParameters3D.new(); var s := SphereShape3D.new(); s.radius = 0.16; q.shape = s; q.collision_mask = 16; q.exclude = _exclus; q.transform.origin = o; q.motion = d * (PORTEE_ACTION - 0.2)
		var fr := e.cast_motion(q)
		if fr.size() == 2 and fr[1] < 1.0:
			q.transform.origin = o + q.motion * fr[1]; q.motion = Vector3.ZERO
			for r in e.intersect_shape(q, 4):
				_cible_action = _utilisable(r.collider)
				if _cible_action: break
	interface.action(str(_cible_action.call("texte_action")) if _cible_action else "")

func _utilisable(c: Variant) -> Node:
	var n := c as Node
	for i in 6:
		if n == null: return null
		if n.has_method("texte_action") and n.has_method("interagir"): return n if str(n.call("texte_action")) != "" else null
		n = n.get_parent()
	return null

func ajouter_munitions(arme: String, n: int) -> void:
	for i in 3:
		if vue.fiches[i].nom == arme:
			reserves[i] = clampi(reserves[i] + n, 0, int(vue.fiches[i].reserve_max)); _joue("ui/Pickup", -9.0); interface.munitions_changees(); return
	push_warning("ajouter_munitions : arme inconnue « %s »" % arme)

func soigner(n: float) -> void:
	if not vivant: return
	sante = clampf(sante + n, 0.0, 100.0); sante_changee.emit(sante); interface.soin(); _joue("ui/Pickup", -11.0, 0.85)

func message(texte: String, duree: float = 3.0) -> void: interface.message(texte, duree)
func objectif(texte: String) -> void: interface.objectif(texte)

# ---------------------------------------------------------------- sac, soin, cocktail

## Ajoute n objets ; renvoie la quantité réellement prise (0 si l'objet est inconnu ou le sac plein).
func ajouter_objet(id: String, n: int = 1) -> int:
	var m := sac.ajouter(id, n)
	if m > 0: _joue("ui/Pickup", -9.0)
	return m

func compter(id: String) -> int: return sac.compter(id)
## Retire n objets, ou rien (et renvoie false) s'il n'y en a pas assez.
func retirer_objet(id: String, n: int = 1) -> bool: return sac.retirer(id, n)

func sac_ouvert() -> bool: return interface != null and interface.sac != null and interface.sac.ouvert

func ouvrir_sac() -> void:
	if not actif or not vivant or en_nage or vue.mode != "" or get_tree().paused: return
	visee = 0.0; _reste_tir = false; _relacher_tir = true; interface.sac.ouvrir(); _joue("loot/Open", -18.0, 1.2)

func sac_ferme() -> void: _reprise = 0.16; _relacher_tir = true; _joue("Weapons/Swing", -22.0, 0.8)

func _refermer_sac() -> void: if sac_ouvert(): interface.sac.fermer(); sac_ferme()

## Pose ce que tiennent les mains (bandage, cocktail) et reprend l'arme. Rien n'est perdu.
func reposer() -> void:
	if vue.mode == "" or vue.jet_en_cours(): return
	vue.liberer_mains(); _soin_id = ""

func utiliser(id: String) -> void:
	var f := ObjetsJoueur.fiche(id)
	if f.is_empty() or compter(id) <= 0:
		if id == "cocktail": message("Pas de cocktail", 1.4)
		return
	match str(f.effet):
		"soin":
			if sante >= 99.5: message("Aucune blessure à soigner", 1.6); return
			if vue.mode != "" or en_nage: return
			_refermer_sac(); vue.annuler_recharge(); visee = 0.0; _soin_id = id; vue.soigner(id == "bandage_propre"); _joue("loot/Search", -14.0)
		"manger", "boire":
			if sante >= 99.5 and (f.effet == "manger" or endurance >= 99.0): message("Pas besoin pour l'instant", 1.6); return
			retirer_objet(id, 1)
			if f.effet == "boire": endurance = 100.0; _essouffle = false; _joue("steps/Water", -20.0, 1.5)
			else: _joue("loot/Open", -10.0, 1.3)
			soigner(float(f.valeur))
		"lancer":
			if en_nage or vue.mode != "": return
			_refermer_sac(); vue.annuler_recharge(); visee = 0.0; vue.prendre_cocktail(); _joue("loot/Search", -14.0)
		"munitions":
			_refermer_sac(); var i := int(f.arme)
			if objet != i: changer(i)
			else: recharger()
		_: message("Sert à fabriquer", 1.6)

## Flèche du bas : prend le bandage le mieux adapté à la blessure.
func soin_rapide() -> void:
	if vue.mode == "soin": return
	if vue.mode == "cocktail": reposer(); return
	var id := "bandage"
	if compter("bandage_propre") > 0 and (sante < 50.0 or compter("bandage") == 0): id = "bandage_propre"
	if compter(id) == 0: message("Pas de bandage", 1.6); return
	utiliser(id)

func _soin_fini() -> void:
	var id := _soin_id; _soin_id = ""
	if id != "" and retirer_objet(id, 1): soigner(float(ObjetsJoueur.fiche(id).valeur)); vibrer(0.25, 0.1, 0.08)

## Commandes pendant que les mains sont prises ; vrai = rien d'autre à faire cette image.
func _commandes_mains() -> bool:
	if Input.is_action_just_pressed("lampe"): lampe_allumee = not lampe_allumee; _joue("ui/Torch", -8.0)
	var autre := Input.is_action_just_pressed("objet_suivant") or Input.is_action_just_pressed("objet_precedent")
	for i in 4: if Input.is_action_just_pressed("objet_%d" % (i + 1)): changer(i); return true
	if vue.mode == "soin":
		if Input.is_action_just_pressed("tirer"): message("Soin interrompu", 1.4)
		if autre or Input.is_action_just_pressed("tirer") or Input.is_action_just_pressed("viser"): reposer()
	elif autre: reposer()
	elif Input.is_action_just_pressed("tirer") and not _relacher_tir and vue.pret_a_lancer(): vue.lancer_cocktail(); _relacher_tir = true; _joue("Weapons/Swing", -5.0, 0.9)
	_demi_auto = true; _tirs = 0; return true

func _lacher_cocktail() -> void:
	if not retirer_objet("cocktail", 1): return
	var c := camera.global_transform; var de := c * Vector3(0.10, 0.02, -0.55)
	if not get_world_3d().direct_space_state.intersect_ray(PhysicsRayQueryParameters3D.create(c.origin, de - c.basis.z * 0.1, 1 | 16, _exclus)).is_empty(): de = c.origin
	var v := (-c.basis.z + Vector3.UP * 0.20).normalized() * 14.5 + velocity * 0.5
	CocktailLance.lancer(get_parent(), Transform3D(c.basis * Basis(Vector3.RIGHT, -0.9), de), v, _exclus, niveau_eau()); vibrer(0.3, 0.2, 0.1); secouer(0.12)

func _lueur_cocktail() -> void:
	var on := vue.mode == "cocktail" and vue._flamme.emitting and actif
	_feu_main.visible = on
	if on: var t := Time.get_ticks_msec() * 0.001; _feu_main.light_energy = 0.55 + 0.10 * sin(t * 19.0) + 0.08 * sin(t * 31.0 + 1.0)

## Jette un objet (un lot pour les munitions) devant soi ; il peut être repris.
func jeter(id: String, case_ := -1) -> void:
	var f := ObjetsJoueur.fiche(id)
	if f.is_empty() or compter(id) <= 0: return
	var n := mini(int(f.get("lot", 1)), compter(id))
	if case_ >= 0 and case_ < ObjetsJoueur.CASES and sac.cases[case_].get("id", "") == id: sac.retirer_case(case_, n)
	else: sac.retirer(id, n)
	var o := ObjetAuSol.creer(id, n); var c := camera.global_transform; var de := c * Vector3(0.05, -0.30, -0.55)
	if not get_world_3d().direct_space_state.intersect_ray(PhysicsRayQueryParameters3D.create(c.origin, de, 1 | 16, _exclus)).is_empty(): de = global_position + Vector3.UP * 0.5
	o.add_collision_exception_with(self); o.transform = Transform3D(Basis(Vector3.UP, _lacet + randf_range(-0.6, 0.6)), de); get_parent().add_child(o); o.linear_velocity = Basis(Vector3.UP, _lacet) * Vector3(randf_range(-0.3, 0.3), 0.6, -1.5) + velocity * 0.5; _joue("Weapons/Swing", -16.0, 0.9)

func _joue_wav(nom: String, db := 0.0, ton := 1.0) -> void:
	_i_son = (_i_son + 1) % _son_arme.size(); var a := _son_arme[_i_son]; a.stream = FeuAuSol.son(nom); a.volume_db = db; a.pitch_scale = ton; a.play()

func choisir_bus() -> void:
	var b := SonsJoueur.bus()
	for a in _son_arme: a.bus = b
	if _coeur: _coeur.bus = b

# ---------------------------------------------------------------- sauvegarde

## Tout ce qu'il faut pour reprendre la partie ; uniquement des nombres, textes, booléens et listes (JSON).
func etat() -> Dictionary:
	var c: Array = []
	for x in sac.cases: c.append([x.id, x.n] if not x.is_empty() else [])
	var p := global_position
	return {"version": 1, "position": [p.x, p.y, p.z], "regard": [_lacet, _tangage], "sante": sante, "endurance": endurance, "munitions": Array(munitions), "reserves": Array(reserves), "objets": c, "objet": objet, "lampe": lampe_allumee, "accroupi": accroupi, "bandage_pose": vue.bande_posee}

static func _nombre(v: Variant, defaut: float, mini_: float, maxi_: float) -> float:
	return clampf(float(v), mini_, maxi_) if (v is float or v is int) and is_finite(float(v)) else defaut

static func _liste(v: Variant, n: int) -> Array: return v if v is Array and (v as Array).size() >= n else []

## Remet un état de etat(), même passé par JSON. Ce qui manque ou ne se comprend pas est laissé tel quel.
func restaurer(d: Dictionary) -> void:
	interface.sac.fermer(); vue.liberer_mains(true); vue.annuler_recharge(); _soin_id = ""; visee = 0.0; _prochain_tir = 0.0
	if not vivant: vivant = true; vue.masquee = not actif; interface.mort_affichee(false)
	var p := _liste(d.get("position"), 3); var q := _liste(d.get("regard"), 2); var ancien := _depart
	if p.size() >= 3 and p.slice(0, 3).all(func(x: Variant) -> bool: return (x is float or x is int) and is_finite(float(x)) and absf(float(x)) < 100000.0): teleporter(Transform3D(Basis(Vector3.UP, _lacet), Vector3(p[0], p[1], p[2])))
	_depart = ancien
	if q.size() >= 2: _lacet = wrapf(_nombre(q[0], _lacet, -1000.0, 1000.0), -PI, PI); _tangage = _nombre(q[1], _tangage, -1.52, 1.52); rotation.y = _lacet
	sante = _nombre(d.get("sante"), sante, 1.0, 100.0); endurance = _nombre(d.get("endurance"), endurance, 0.0, 100.0)
	var m := _liste(d.get("munitions"), 3); var e := _liste(d.get("reserves"), 3)
	for i in 3:
		if m.size() > i: munitions[i] = int(_nombre(m[i], munitions[i], 0, int(vue.fiches[i].chargeur) + (1 if i == 0 else 0)))
		if e.size() > i: reserves[i] = int(_nombre(e[i], reserves[i], 0, int(vue.fiches[i].reserve_max)))
	if d.get("objets") is Array:
		for c in sac.cases: c.clear()
		var i := 0
		for x: Variant in d["objets"]:
			if i >= sac.cases.size(): break
			if x is Array and (x as Array).size() >= 2 and x[0] is String and ObjetsJoueur.existe(x[0]) and SacJoueur.arme_de(x[0]) < 0:
				var n := int(_nombre(x[1], 0, 0, int(ObjetsJoueur.fiche(x[0]).pile))); if n > 0: sac.cases[i] = {"id": x[0], "n": n}
			i += 1
		sac.change.emit()
	if d.get("lampe") is bool: lampe_allumee = d["lampe"]
	if d.get("accroupi") is bool: accroupi = d["accroupi"]
	if d.get("bandage_pose") is bool: vue.bande_posee = d["bandage_pose"]
	objet = int(_nombre(d.get("objet"), objet, 0, 3)); vue.poser(objet, objet < 3 and munitions[objet] == 0)
	_placer_tete(0.0, 1.0); _maj_lampe(); interface.objet_change(); sante_changee.emit(sante)

# ---------------------------------------------------------------- santé

func toucher(degats: float, point: Vector3, direction: Vector3, _os := "", force := 0.0) -> void:
	if not actif or not vivant or degats <= 0.0: return
	sante = maxf(0.0, sante - degats); _regen_sante = 9.0; sante_changee.emit(sante)
	if vue.mode == "soin": reposer(); message("Soin interrompu", 1.4)
	var d := Vector3(direction.x, 0, direction.z); if d.length() < 0.05: d = global_position - point; d.y = 0.0
	if d.length() > 0.02:
		var l := Basis(Vector3.UP, _lacet).inverse() * -d.normalized(); interface.blessure(atan2(l.x, -l.z), degats); velocity += d.normalized() * minf(force * 0.02 + degats * 0.02, 1.6)
	else: interface.blessure(0.0, degats)
	var f := clampf(degats / 30.0, 0.25, 1.0); secouer(0.35 * f + 0.15); vibrer(0.5 * f + 0.2, 0.9 * f, 0.22); _joue("Weapons/HitBody", -5.0, 0.85)
	vue.choc(Vector3(randf_range(-0.2, 0.2), -0.3 * f, 0.25 * f)); _recul_cam += Vector2(randf_range(-1.5, 2.0), randf_range(-2.2, 2.2)) * f
	if sante <= 0.0: _mourir()

var _regen_sante := 0.0

func _vie(dt: float) -> void:
	_regen_sante -= dt   # sans soin, le souffle ne revient que jusqu'à un tiers
	if _regen_sante <= 0.0 and sante < 34.0: sante = minf(34.0, sante + 1.6 * dt)

func _mourir() -> void:
	vivant = false; visee = 0.0; en_course = false; _t_mort = 0.0; _coeur.stop(); vue.annuler_recharge(); vue.liberer_mains(true); _soin_id = ""; interface.sac.fermer(); vue.masquee = true; interface.mort_affichee(true); _joue("music/StingDeath", -6.0); vibrer(1.0, 1.0, 0.5); _maj_lampe(); mort.emit()

func _tomber(dt: float) -> void:
	_t_mort += dt; var k := smoothstep(0.0, 1.0, minf(1.0, _t_mort / 0.95)); k = k * k
	tete.global_position = _p_apres + Vector3.UP * lerpf(_oeil, 0.24, k); camera.position = Vector3(0.0, 0.0, 0.0); camera.rotation = Vector3(lerpf(_tangage, 0.12, k), 0.0, deg_to_rad(68.0) * k); tete.global_basis = Basis(Vector3.UP, _lacet)
	if _t_mort > delai_reapparition and reapparition_auto: reapparaitre()

func reapparaitre() -> void:
	var m := monde(); var t := _depart
	if m and m.has_method("depart"): t = m.call("depart")
	vivant = true; vue.bande_posee = false; sante = 100.0; endurance = 100.0; accroupi = false; _essouffle = false; _secousse = 0.0; _recul_cam = Vector2.ZERO; _recul_rendu = Vector2.ZERO
	for i in 3: munitions[i] = int(vue.fiches[i].chargeur); reserves[i] = maxi(reserves[i], int(vue.fiches[i].reserve) / 2)
	teleporter(t); vue.masquee = not actif; interface.mort_affichee(false); interface.munitions_changees(); sante_changee.emit(sante); reapparu.emit()

func teleporter(t: Transform3D) -> void:
	velocity = Vector3.ZERO; global_position = t.origin + Vector3.UP * 0.03; _lacet = t.basis.get_euler().y; _tangage = 0.0; rotation = Vector3(0, _lacet, 0); _p_avant = global_position; _p_apres = global_position; _air = 0.0; _vy_chute = 0.0; _marche_douce = 0.0; _depart = t; _placer_tete(0.0, 1.0)

func secouer(force: float) -> void: _secousse = clampf(maxf(_secousse, 0.0) + force * 0.8, 0.0, 1.1)

func vibrer(aigu: float, grave: float, duree: float) -> void:
	if not vibrations or not EntreesJoueur.manette_active: return
	for j in Input.get_connected_joypads(): Input.start_joy_vibration(j, clampf(aigu, 0.0, 1.0), clampf(grave, 0.0, 1.0), duree)

# ---------------------------------------------------------------- réglages

func _charger_reglages() -> void:
	var c := ConfigFile.new()
	if retenir_reglages and c.load("user://reglages.cfg") == OK: sensibilite = c.get_value("joueur", "sensibilite", 1.0); inverser_y = c.get_value("joueur", "inverser_y", false); vibrations = c.get_value("joueur", "vibrations", true)
	interface.reglages_charges(c)

func enregistrer_reglages(plus: Dictionary, sons: Dictionary = {}) -> void:
	var c := ConfigFile.new(); c.load("user://reglages.cfg"); c.set_value("joueur", "sensibilite", sensibilite); c.set_value("joueur", "inverser_y", inverser_y); c.set_value("joueur", "vibrations", vibrations)
	for k: String in plus: c.set_value("image", k, plus[k])
	for k: String in sons: c.set_value("audio", k, sons[k])
	c.save("user://reglages.cfg")
