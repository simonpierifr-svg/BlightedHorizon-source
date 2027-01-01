extends Node3D
## Scène d'essai. godot --headless --fixed-fps 60 --path . res://joueur/essai.tscn -- essais
## Images : photo.sh --fixed-fps 30 --resolution 960x540 res://joueur/essai.tscn -- images <liste> <dossier>

class Cible extends StaticBody3D:
	var recus: Array = []
	func toucher(d: float, p: Vector3, dir: Vector3, os: String, f: float) -> void: recus.append([d, p, dir, os, f])
class Levier extends StaticBody3D:
	var fois := 0
	func texte_action() -> String: return "Fouiller la caisse"
	func interagir(j: Node3D) -> void: fois += 1; j.call("ajouter_munitions", "pistolet", 8)
class Oreille extends Node3D:
	var bruits: Array = []
	func entendre(p: Vector3, r: float) -> void: bruits.append([p, r])
class FauxMonde extends Node3D:
	const EAU := 0.0
	var q := -1
	func matiere(p: Vector3) -> String: return "boue" if p.x > 6.0 else "terre"
	func qualite(n: int) -> void: q = n
	func depart() -> Transform3D: return Transform3D(Basis.IDENTITY, Vector3(0, 0.02, 4))

var j: Joueur
var soleil: DirectionalLight3D
var environ: Environment
var cible: Cible
var levier: Levier
var oreille: Oreille
var monde: FauxMonde
var caisses: Array[RigidBody3D] = []
var echecs := 0
var reussis := 0

func _ready() -> void:
	_decor(); j = (load("res://joueur/joueur.tscn") as PackedScene).instantiate(); j.position = Vector3(0, 0.02, 4); j.retenir_reglages = false; add_child(j)
	var a := OS.get_cmdline_user_args()
	if a.size() > 0 and a[0] == "essais": await _essais()
	elif a.size() > 0 and a[0] == "images": await _images(a[1].split(","), a[2])
	else: return
	j.queue_free(); await _t(0.3); OS.delay_msec(400); await _t(0.1)   # le fil audio rend ses sons en temps réel
	get_tree().quit(1 if echecs > 0 else 0)

func _corps(t: Vector3, p: Vector3, c: Color, m: String, n: PhysicsBody3D = null, rot := Vector3.ZERO) -> PhysicsBody3D:
	if n == null: n = StaticBody3D.new()
	var f := CollisionShape3D.new(); var b := BoxShape3D.new(); b.size = t; f.shape = b; n.add_child(f); var mi := MeshInstance3D.new(); var bm := BoxMesh.new(); bm.size = t; mi.mesh = bm
	var x := StandardMaterial3D.new(); x.albedo_color = c; x.roughness = 0.9; var nt := NoiseTexture2D.new(); nt.noise = FastNoiseLite.new(); nt.seamless = true; nt.width = 256; nt.height = 256; var gr := Gradient.new(); gr.colors = PackedColorArray([Color(0.6, 0.6, 0.6), Color(1.1, 1.1, 1.1)]); nt.color_ramp = gr; x.albedo_texture = nt; x.uv1_triplanar = true; x.uv1_scale = Vector3.ONE * 0.5; mi.material_override = x
	n.add_child(mi); n.position = p; n.rotation_degrees = rot; n.set_meta("matiere", m); add_child(n); return n

func _decor() -> void:
	var e := WorldEnvironment.new(); var v := Environment.new(); v.background_mode = Environment.BG_SKY; v.sky = Sky.new(); var ps := ProceduralSkyMaterial.new(); ps.sky_top_color = Color(0.22, 0.27, 0.33); ps.sky_horizon_color = Color(0.62, 0.55, 0.46); ps.ground_horizon_color = Color(0.40, 0.36, 0.31); ps.ground_bottom_color = Color(0.12, 0.11, 0.10); v.sky.sky_material = ps
	v.ambient_light_source = Environment.AMBIENT_SOURCE_SKY; v.ambient_light_energy = 0.9; v.tonemap_mode = Environment.TONE_MAPPER_AGX; v.ssao_enabled = true; e.environment = v; environ = v; add_child(e)
	var s := DirectionalLight3D.new(); soleil = s; s.rotation_degrees = Vector3(-32, 38, 0); s.light_energy = 1.5; s.light_color = Color(1.0, 0.87, 0.70); s.shadow_enabled = true; add_child(s)
	monde = FauxMonde.new(); monde.name = "Monde"; monde.add_to_group("monde"); add_child(monde)
	_corps(Vector3(60, 1, 34), Vector3(0, -0.5, -3), Color(0.30, 0.28, 0.23), "terre")
	_corps(Vector3(6, 3, 0.3), Vector3(5, 1.5, -5), Color(0.52, 0.50, 0.47), "pierre"); _corps(Vector3(2, 2.4, 0.12), Vector3(-5, 1.2, -5), Color(0.40, 0.29, 0.19), "bois"); _corps(Vector3(1.6, 2.2, 0.08), Vector3(-7.5, 1.1, -5), Color(0.24, 0.27, 0.27), "metal")
	for i in 5: _corps(Vector3(2, 0.22 * (i + 1), 0.34), Vector3(-10, 0.11 * (i + 1), -1.0 - 0.34 * i), Color(0.42, 0.42, 0.42), "pierre")
	_corps(Vector3(2, 1.1, 3), Vector3(-10, 0.55, -4.03), Color(0.42, 0.42, 0.42), "pierre")
	_corps(Vector3(3, 0.3, 8), Vector3(12, 0.9, -4), Color(0.35, 0.33, 0.28), "terre", null, Vector3(28, 0, 0))
	# bassin : fond à -4, bord au nord
	_corps(Vector3(60, 1, 20), Vector3(0, -4.5, 24), Color(0.14, 0.15, 0.13), "boue")
	cible = Cible.new(); cible.collision_layer = 4; cible.set_meta("os", "Tete"); _corps(Vector3(0.5, 1.8, 0.3), Vector3(0, 0.9, -8), Color(0.42, 0.16, 0.12), "chair", cible)
	levier = Levier.new(); levier.collision_layer = 16; _corps(Vector3(0.5, 0.5, 0.5), Vector3(3.0, 1.2, 2.5), Color(0.33, 0.35, 0.22), "bois", levier)
	for i in 3: var r := RigidBody3D.new(); r.mass = 6.0; r.collision_layer = 16; r.collision_mask = 31; caisses.append(_corps(Vector3.ONE * 0.5, Vector3(-2.2, 0.26 + 0.52 * i, -4.5), Color(0.36, 0.28, 0.18), "bois", r) as RigidBody3D)
	oreille = Oreille.new(); oreille.add_to_group("infectes"); add_child(oreille); oreille.position = Vector3(0, 0, -200)

# ---------------------------------------------------------------- outils

func _t(s: float) -> void:
	var n := roundi(s * Engine.physics_ticks_per_second)
	for i in n: await get_tree().physics_frame
	await get_tree().process_frame

func _axe(a: JoyAxis, v: float) -> void: var e := InputEventJoypadMotion.new(); e.axis = a; e.axis_value = v; Input.parse_input_event(e); Input.flush_buffered_events()
func _btn(b: JoyButton, v: bool) -> void: var e := InputEventJoypadButton.new(); e.button_index = b; e.pressed = v; e.pressure = float(v); Input.parse_input_event(e); Input.flush_buffered_events()
func _tape(b: JoyButton, d := 0.08) -> void: _btn(b, true); await _t(d); _btn(b, false); await _t(0.05)
func _cle(k: Key, v: bool) -> void: var e := InputEventKey.new(); e.physical_keycode = k; e.pressed = v; Input.parse_input_event(e); Input.flush_buffered_events()
func _ok(nom: String, c: bool, d: Variant = "") -> void:
	if c: reussis += 1
	else: echecs += 1
	print("  %s  %s  %s" % ["OK   " if c else "ÉCHEC", nom, d])
func _place(p: Vector3, lacet := 0.0, tangage := 0.0) -> void: j.teleporter(Transform3D(Basis(Vector3.UP, lacet), p)); j._tangage = tangage; await _t(0.15)
func _viser_point(p: Vector3) -> void: var d := p - j.camera.global_position; j._lacet = atan2(-d.x, -d.z); j._tangage = atan2(d.y, Vector2(d.x, d.z).length()); await _t(0.05)

func _essais() -> void:
	await _t(0.5)
	print("== déplacement (manette)")
	var z := j.global_position.z; _axe(JOY_AXIS_LEFT_Y, -1.0); await _t(0.1); var v1 := -j.velocity.z; await _t(0.9)
	_ok("avance au stick gauche", z - j.global_position.z > 1.8, z - j.global_position.z); _ok("accélère progressivement", v1 > 0.3 and v1 < 2.4 and -j.velocity.z > 2.4, [v1, -j.velocity.z])
	_axe(JOY_AXIS_LEFT_Y, 0.0); await _t(0.05); var v2 := -j.velocity.z; await _t(0.6); _ok("inertie à l'arrêt", v2 > 0.6 and j.velocity.length() < 0.1, [v2, j.velocity.length()])
	await _place(Vector3(2, 0.02, 10)); _axe(JOY_AXIS_LEFT_Y, -1.0); await _t(0.2); await _tape(JOY_BUTTON_LEFT_STICK); await _t(0.8); _ok("L3 : course maintenue", j.en_course and -j.velocity.z > 4.6, -j.velocity.z); _ok("la course coûte de l'endurance", j.endurance < 97.0, j.endurance)
	_axe(JOY_AXIS_LEFT_Y, 0.0); await _t(0.5); _ok("arrêt de la course", not j.en_course)
	await _tape(JOY_BUTTON_B); await _t(0.5); _ok("rond : accroupi", j.accroupi and j._forme.height < 1.2, j._forme.height); await _tape(JOY_BUTTON_B); await _t(0.7); _ok("rond : debout", not j.accroupi and j._forme.height > 1.7)
	var y := j.global_position.y; var hm := 0.0; _btn(JOY_BUTTON_A, true)
	for i in 60: await get_tree().physics_frame; hm = maxf(hm, j.global_position.y - y)
	_btn(JOY_BUTTON_A, false); await _t(0.4); _ok("croix : saut", hm > 0.55 and hm < 1.1 and j.is_on_floor(), hm)
	var lac := j._lacet; _axe(JOY_AXIS_RIGHT_X, 0.08); await _t(0.3); _ok("zone morte du stick droit", absf(j._lacet - lac) < 0.0001); _axe(JOY_AXIS_RIGHT_X, 1.0); await _t(0.3); _axe(JOY_AXIS_RIGHT_X, 0.0); await _t(0.1); _ok("stick droit : regard", lac - j._lacet > 0.8, lac - j._lacet)
	_cle(KEY_W, true); await _place(Vector3(2, 0.02, 10)); await _t(0.6); _cle(KEY_W, false); _ok("clavier : touche Z (position W)", j.global_position.z < 9.0, j.global_position.z)
	await _t(0.4); await _place(Vector3(-10, 0.02, 1.0)); _axe(JOY_AXIS_LEFT_Y, -1.0); await _t(1.9); _axe(JOY_AXIS_LEFT_Y, 0.0); await _t(0.3); _ok("monte l'escalier", j.global_position.y > 1.0, j.global_position); var bas := 9.0; _axe(JOY_AXIS_LEFT_Y, 1.0)
	for i in 140: await get_tree().physics_frame; bas = minf(bas, j.velocity.y)
	_axe(JOY_AXIS_LEFT_Y, 0.0); await _t(0.3); _ok("redescend sans tomber", j.global_position.y < 0.05 and bas > -2.0, [j.global_position.y, bas])
	await _place(Vector3(12, 0.02, 2.5)); _axe(JOY_AXIS_LEFT_Y, -1.0); await _t(3.6); _axe(JOY_AXIS_LEFT_Y, 0.0); await _t(0.3); _ok("monte la pente de 28°", j.global_position.y > 1.2, j.global_position)
	print("   bruits de pas entendus : ", oreille.bruits.size()); _ok("entendre() appelé par les pas", oreille.bruits.size() > 8); _ok("matière du sol (terre, boue)", j.matiere_sol() == "terre")
	print("== eau"); await _place(Vector3(0, -1.0, 20)); await _t(2.5); _ok("nage : flotte à la surface", j.en_nage and absf(j.camera.global_position.y) < 0.45, j.camera.global_position.y); z = j.global_position.z; _axe(JOY_AXIS_LEFT_Y, -1.0); await _t(1.5); _axe(JOY_AXIS_LEFT_Y, 0.0); _ok("nage : avance", z - j.global_position.z > 1.4, z - j.global_position.z)
	print("== objets"); await _place(Vector3(0, 0.02, 4)); await _t(0.4); await _tape(JOY_BUTTON_RIGHT_SHOULDER); await _t(0.9); _ok("R1 : pistolet", j.objet == 1 and j.vue.actuelle == 1 and not j.vue.occupee()); await _tape(JOY_BUTTON_LEFT_SHOULDER); await _t(0.9); _ok("L1 : fusil d'assaut", j.objet == 0 and j.vue.actuelle == 0)
	await _tape(JOY_BUTTON_LEFT_SHOULDER); await _tape(JOY_BUTTON_LEFT_SHOULDER); await _t(1.2); _ok("L1 deux fois vite : fusil de chasse", j.objet == 2 and j.vue.actuelle == 2, [j.objet, j.vue.actuelle]); await _tape(JOY_BUTTON_RIGHT_SHOULDER); await _tape(JOY_BUTTON_RIGHT_SHOULDER); await _t(1.2); _ok("retour au fusil d'assaut", j.objet == 0 and j.vue.actuelle == 0)
	print("== visée"); _axe(JOY_AXIS_TRIGGER_LEFT, 1.0); await _t(0.7); var f := j.vue.fiche(); var a: Vector3 = j.vue.transfo_arme * (f.mire_arriere as Vector3); var b: Vector3 = j.vue.transfo_arme * (f.mire_avant as Vector3); _ok("L2 : organes de visée au centre", j.visee > 0.99 and maxf(Vector2(a.x, a.y).length(), Vector2(b.x, b.y).length()) < 0.004, [a, b])
	print("== tir"); await _viser_point(Vector3(0, 1.2, -8)); _axe(JOY_AXIS_TRIGGER_RIGHT, 1.0); await _t(0.36); _axe(JOY_AXIS_TRIGGER_RIGHT, 0.0); await _t(0.1); var n := 30 - j.munitions[0]; _ok("R2 : rafale à la bonne cadence", n >= 3 and n <= 5, n); _ok("la cible reçoit toucher()", cible.recus.size() >= 2, cible.recus.size()); if cible.recus.size() > 0: _ok("os transmis", cible.recus[0][3] == "Tete", cible.recus[0]); _ok("entendre() à 75 m", oreille.bruits.any(func(q: Array) -> bool: return q[1] >= 75.0))
	_axe(JOY_AXIS_TRIGGER_LEFT, 0.0); await _t(0.4); print("== rechargement"); await _tape(JOY_BUTTON_X); _ok("carré : recharge en cours", j.vue.recharge_en_cours()); await _t(2.7); _ok("chargeur plein, réserve entamée", j.munitions[0] == 31 and j.reserves[0] == 90 - n - 1 and not j.vue.occupee(), [j.munitions[0], j.reserves[0]])
	j.munitions[0] = 1; _axe(JOY_AXIS_TRIGGER_RIGHT, 1.0); await _t(0.7); _axe(JOY_AXIS_TRIGGER_RIGHT, 0.0); _ok("à vide : recharge toute seule", j.munitions[0] == 0 and j.vue.recharge_en_cours()); await _t(3.4); _ok("rechargement à vide", j.munitions[0] == 30, j.munitions[0])
	for i in [1, 2]:
		j.changer(i); await _t(0.9); cible.recus.clear(); await _viser_point(Vector3(0, 1.0, -8)); _axe(JOY_AXIS_TRIGGER_RIGHT, 1.0); await _t(0.5); _axe(JOY_AXIS_TRIGGER_RIGHT, 0.0); await _t(0.2); var pl: int = j.vue.fiches[i].chargeur; _ok("%s : un coup par pression" % j.vue.fiches[i].titre, j.munitions[i] == pl - 1 and cible.recus.size() >= 1, [j.munitions[i], cible.recus.size()])
		j.munitions[i] = 0; j.recharger(); await _t(3.2); _ok("%s : rechargé" % j.vue.fiches[i].titre, j.munitions[i] == pl and not j.vue.occupee(), j.munitions[i])
	j.changer(0); await _t(0.9); await _viser_point(caisses[1].global_position); var p0 := caisses[1].global_position; _axe(JOY_AXIS_TRIGGER_RIGHT, 1.0); await _t(0.4); _axe(JOY_AXIS_TRIGGER_RIGHT, 0.0); await _t(0.6); _ok("impulsion sur une caisse", caisses[1].global_position.distance_to(p0) > 0.1, caisses[1].global_position.distance_to(p0)); _ok("décalques posés", j.effets._decalques.size() > 0, j.effets._decalques.size())
	for q: Vector3 in [Vector3(5, 1.5, -5), Vector3(-5, 1.2, -5), Vector3(-7.5, 1.1, -5), Vector3(1, 0, 0)]: await _viser_point(q); _axe(JOY_AXIS_TRIGGER_RIGHT, 1.0); await _t(0.15); _axe(JOY_AXIS_TRIGGER_RIGHT, 0.0); await _t(0.1)
	print("== crosse"); await _place(Vector3(0, 0.02, -6.9)); cible.recus.clear(); await _tape(JOY_BUTTON_RIGHT_STICK); await _t(0.8); _ok("R3 : coup de crosse", cible.recus.size() == 1, cible.recus)
	print("== interaction"); await _place(Vector3(3.0, 0.02, 4.3)); await _viser_point(levier.position); await _t(0.1); _ok("texte d'action affiché", j.interface._action.visible and j.interface._action_txt.text == "Fouiller la caisse"); var r := j.reserves[1]; await _tape(JOY_BUTTON_Y); _ok("triangle : interagir(joueur)", levier.fois == 1); _ok("ajouter_munitions(\"pistolet\", 8)", j.reserves[1] == r + 8, j.reserves[1]); await _viser_point(Vector3(3, 5, -20)); await _t(0.1); _ok("texte effacé hors de vue", not j.interface._action.visible)
	r = j.reserves[2]; j.ajouter_munitions("fusil_pompe", 500); _ok("réserve plafonnée", j.reserves[2] == int(j.vue.fiches[2].reserve_max), j.reserves[2])
	j.message("La radio grésille.", 1.0); j.objectif("Rejoindre le camp"); await _t(0.4); _ok("message et objectif", j.interface._msg.modulate.a > 0.9 and j.interface._obj.text == "Rejoindre le camp"); await _t(1.2); _ok("le message s'efface", j.interface._msg.modulate.a < 0.05)
	print("== actif"); j.actif = false; _axe(JOY_AXIS_LEFT_Y, -1.0); _axe(JOY_AXIS_TRIGGER_RIGHT, 1.0); var m0 := j.munitions[0]; z = j.global_position.z; await _t(0.5); _ok("actif = false : ni entrées, ni interface, ni caméra", absf(j.global_position.z - z) < 0.02 and j.munitions[0] == m0 and not j.interface.visible and not j.camera.current and not j.vue.visible); _axe(JOY_AXIS_LEFT_Y, 0.0); _axe(JOY_AXIS_TRIGGER_RIGHT, 0.0); var pv := j.sante; j.toucher(50.0, j.global_position, Vector3.RIGHT, "", 0.0); _ok("actif = false : aucun dégât", j.sante == pv, j.sante)
	j.interface.ouvrir_pause(); await get_tree().process_frame; _ok("réglages ouverts depuis le titre : menu seul, « Retour »", j.interface.visible and j.interface._pause.is_visible_in_tree() and not j.interface._arme_bloc.visible and not j.interface._reticule.visible and j.interface._lignes[0].text == "Retour")
	await _tape(JOY_BUTTON_B); _ok("fermeture : interface de nouveau cachée", not j.interface.visible and not get_tree().paused and j.interface._arme_bloc.visible); j.actif = true; await _t(0.2); _ok("actif = true : tout revient", j.interface.visible and j.camera.current and j.vue.visible)
	print("== lampe"); await _tape(JOY_BUTTON_DPAD_UP); _ok("flèche haut : lampe", j.lampe_allumee and j._spot.visible); await _tape(JOY_BUTTON_DPAD_UP); _ok("lampe éteinte", not j._spot.visible)
	print("== pause"); await _tape(JOY_BUTTON_START); _ok("Options : pause", get_tree().paused and j.interface.pause_ouverte())
	var foc := func() -> String: var c := get_viewport().gui_get_focus_owner(); return (c as Button).text if c is Button else "?"
	_ok("premier choix sélectionné", foc.call() == "Reprendre", foc.call())
	await _tape(JOY_BUTTON_DPAD_DOWN); _ok("flèche bas : sensibilité", foc.call() == "Sensibilité du regard", foc.call()); var se := j.sensibilite; await _tape(JOY_BUTTON_DPAD_RIGHT); _ok("flèche droite : +10 %", is_equal_approx(j.sensibilite, se + 0.1), j.sensibilite); await _tape(JOY_BUTTON_DPAD_LEFT)
	for i in 3: await _tape(JOY_BUTTON_DPAD_DOWN)
	await _tape(JOY_BUTTON_DPAD_RIGHT); _ok("qualité transmise à monde.qualite()", monde.q == 3, monde.q); await _tape(JOY_BUTTON_DPAD_LEFT); await _tape(JOY_BUTTON_B); _ok("rond : reprise du jeu", not get_tree().paused)
	print("== santé et mort"); await _t(0.3); j.toucher(30.0, j.global_position + Vector3(0, 1, 2), Vector3(0, 0, -1), "", 10.0); _ok("dégâts reçus", is_equal_approx(j.sante, 70.0), j.sante); _ok("voile rouge par l'arrière", j.interface._blessures.size() == 1 and absf(absf(j.interface._blessures[0].a) - PI) < 0.6, j.interface._blessures); j.soigner(20.0); _ok("soigner(20)", is_equal_approx(j.sante, 90.0)); j.secouer(0.5); await _t(0.1)
	var morts := [0]; j.mort.connect(func() -> void: morts[0] += 1); j.toucher(500.0, j.global_position, Vector3.RIGHT, "", 0.0); await _t(1.5); _ok("mort : signal émis une fois", morts[0] == 1 and not j.vivant); _ok("caméra au sol", j.tete.global_position.y - j.global_position.y < 0.4); await _t(4.0); _ok("réapparition au départ", j.vivant and j.sante == 100.0 and j.global_position.distance_to(Vector3(0, 0, 4)) < 0.3, j.global_position)
	print("== RÉSULTAT : %d réussis, %d échecs" % [reussis, echecs])

# ---------------------------------------------------------------- images

func _photo(f: String) -> void:
	await RenderingServer.frame_post_draw; get_viewport().get_texture().get_image().save_png(f); print("image ", f)

func _nuit(n: bool) -> void: soleil.visible = not n; environ.background_energy_multiplier = 0.03 if n else 1.0; environ.ambient_light_energy = 0.03 if n else 0.9

func _images(l: PackedStringArray, d: String) -> void:
	for i in 3: await get_tree().process_frame
	for k in l:
		var c := k.split("-"); var arme: int = {"fusil": 0, "pistolet": 1, "pompe": 2, "lampe": 3}.get(c[0], 0)
		if arme != j.objet: j.changer(arme); await _t(0.8)
		var quoi := c[1] if c.size() > 1 else "repos"
		if quoi == "vise": _axe(JOY_AXIS_TRIGGER_LEFT, 1.0); await _t(0.5)
		elif quoi == "tir": j._tirer(j.vue.fiche())
		elif quoi == "tirvise": _axe(JOY_AXIS_TRIGGER_LEFT, 1.0); await _t(0.5); j._tirer(j.vue.fiche())
		elif quoi == "rech": j.vue.recharger(c.size() > 3); j.vue._t_recharge = float(c[2]) - 0.04; await _t(0.04)
		elif quoi == "course": await _place(Vector3(1, 0.02, 12)); _axe(JOY_AXIS_LEFT_Y, -1.0); await _t(0.1); await _tape(JOY_BUTTON_LEFT_STICK); await _t(0.9)
		elif quoi == "nuit": _nuit(true); j.lampe_allumee = true; await _t(0.05)
		elif quoi == "nuittir": _nuit(true); j._tirer(j.vue.fiche())
		elif quoi == "crosse": j.vue.coup_de_crosse(); j.vue._t_coup = 0.2
		elif quoi == "sol": _nuit(true); j.lampe_allumee = true; await _place(Vector3(0, 0.02, 2), 0.35, -0.16)
		elif quoi == "mur": await _place(Vector3(5, 0.02, -4.2)); await _t(0.5)
		elif quoi == "impacts": await _place(Vector3(-6, 0.02, -3.2)); for q: Vector3 in [Vector3(-7.4, 1.5, -5), Vector3(-5.3, 1.4, -5), Vector3(-5.7, 1.6, -5)]: await _viser_point(q); j._tirer(j.vue.fiche()); await _t(0.12)
		elif quoi == "blesse": j.toucher(60.0, j.global_position, Vector3(-1, 0, 0.2), "", 0.0); await _t(0.1)
		elif quoi == "pause": j.interface.ouvrir_pause(); await get_tree().process_frame
		elif quoi == "action": await _place(Vector3(3.0, 0.02, 4.0)); await _viser_point(levier.position); j.message("On dirait qu'il reste des munitions.", 3.0); j.objectif("Trouver la radio du camp"); await _t(0.5)
		if quoi.begins_with("gros"): await _gros(k, d, c); continue
		for i in (0 if quoi.ends_with("tir") or quoi in ["tirvise", "crosse"] else 3): await get_tree().process_frame
		await _photo("%s/%s.png" % [d, k]); _axe(JOY_AXIS_TRIGGER_LEFT, 0.0); _axe(JOY_AXIS_LEFT_Y, 0.0); j.lampe_allumee = false; _nuit(false); j.vue.annuler_recharge(); j.vue._course = 0.0; if j.interface.pause_ouverte(): j.interface.fermer_pause()
		await _t(0.3)

## Gros plans des mains : quatre vues réunies sur une image (gauche, droite, dessus, dessous-face).
func _gros(k: String, d: String, c: PackedStringArray) -> void:
	if c.size() > 2: j.vue.recharger(c.size() > 3); j.vue._t_recharge = float(c[2]) - 0.02; await get_tree().process_frame
	var cam := Camera3D.new(); j.camera.add_child(cam); cam.fov = 50; cam.near = 0.02; j.interface.visible = false; cam.make_current(); cam.physics_interpolation_mode = Node.PHYSICS_INTERPOLATION_MODE_OFF
	var env := Environment.new(); env.background_mode = Environment.BG_COLOR; env.background_color = Color(0.32, 0.34, 0.36); env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR; env.ambient_light_color = Color.WHITE; env.ambient_light_energy = 0.55; env.tonemap_mode = Environment.TONE_MAPPER_AGX; env.ssao_enabled = true; cam.environment = env; cam.cull_mask = 2
	var o: Vector3 = j.vue.transfo_arme * ([Vector3(-0.007, 0.03, -0.02), Vector3(0, 0, 0.03), Vector3(0, 0.03, -0.04), Vector3(0, 0, 0)][j.objet] as Vector3); var l := [0.52, 0.34, 0.52, 0.34][j.objet] as float; var g: Image
	var v: Array[Vector3] = [Vector3(-1, 0.25, -0.15), Vector3(1, 0.2, 0.1), Vector3(-0.15, 1, 0.35), Vector3(-0.5, -0.55, -1)]
	for i in 4:
		cam.position = o + v[i].normalized() * l; cam.basis = Basis.looking_at(o - cam.position, Vector3.UP)
		if c.size() > 2: j.vue._t_recharge = float(c[2]) - 1.0 / 30.0
		await get_tree().process_frame; await RenderingServer.frame_post_draw
		var im := get_viewport().get_texture().get_image(); im.resize(960, 540); im.convert(Image.FORMAT_RGB8)
		if g == null: g = Image.create(1920, 1080, false, Image.FORMAT_RGB8)
		g.blit_rect(im, Rect2i(0, 0, 960, 540), Vector2i(i % 2 * 960, i / 2 * 540))
	g.save_png("%s/%s.png" % [d, k]); print("image ", k); cam.queue_free(); j.camera.make_current(); j.interface.visible = true; j.vue.annuler_recharge()
