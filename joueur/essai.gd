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
	await _essais_v2()
	print("== RÉSULTAT : %d réussis, %d échecs" % [reussis, echecs])

## Version 2 : sac, fabrication, soin, cocktail, sauvegarde, réglages.
func _essais_v2() -> void:
	var inv := j.interface.sac; await _place(Vector3(0, 0.02, 4)); await _t(0.3); var nb := ObjetsJoueur.ids()
	print("== sac"); _ok("ajouter_objet renvoie la quantité prise", j.ajouter_objet("tissu", 12) == 12 and j.compter("tissu") == 12 and j.ajouter_objet("inconnu", 3) == 0); _ok("piles de 10", j.sac.cases[0].n == 10 and j.sac.cases[1].n == 2, j.sac.cases)
	_ok("retirer_objet : tout ou rien", not j.retirer_objet("tissu", 13) and j.compter("tissu") == 12 and j.retirer_objet("tissu", 3) and j.compter("tissu") == 9)
	j.reserves[1] = 90; _ok("munitions : réserve plafonnée", j.ajouter_objet("cartouches_pistolet", 20) == 6 and j.compter("cartouches_pistolet") == 96 and j.reserves[1] == 96)
	await _tape(JOY_BUTTON_TOUCHPAD); _ok("pavé tactile : sac ouvert sans pause", inv.ouvert and inv.visible and not get_tree().paused); await _t(0.3); _ok("arme baissée, réticule caché", j.vue._range > 0.4 and j.interface._alpha_ret < 0.1)
	var lac := j._lacet; var m := j.munitions[0]; var z := j.global_position.z; _axe(JOY_AXIS_RIGHT_X, 1.0); _axe(JOY_AXIS_TRIGGER_RIGHT, 1.0); _axe(JOY_AXIS_LEFT_Y, -1.0); await _t(0.5); _axe(JOY_AXIS_RIGHT_X, 0.0); _axe(JOY_AXIS_LEFT_Y, 0.0); _ok("sac ouvert : ni tir ni regard, on marche", j._lacet == lac and j.munitions[0] == m and z - j.global_position.z > 0.4, z - j.global_position.z)
	var pv := j.sante; j.toucher(20.0, j.global_position, Vector3.RIGHT, "", 0.0); _ok("sac ouvert : vulnérable", j.sante < pv and inv.ouvert)
	await _tape(JOY_BUTTON_DPAD_RIGHT); await _tape(JOY_BUTTON_DPAD_DOWN); _ok("croix directionnelle : case 5", inv.choix == 5, inv.choix); await _tape(JOY_BUTTON_DPAD_UP); await _tape(JOY_BUTTON_DPAD_LEFT); _ok("la lampe ne s'allume pas", not j.lampe_allumee)
	var av := j.compter("tissu"); await _tape(JOY_BUTTON_X); await _t(0.8); var sol := get_tree().get_nodes_in_group("objets_au_sol"); _ok("carré : jeter un objet au sol", j.compter("tissu") == av - 1 and sol.size() == 1 and absf(sol[0].global_position.y) < 0.1, [j.compter("tissu"), sol.size(), sol[0].global_position if sol.size() > 0 else 0])
	await _tape(JOY_BUTTON_B); await _t(0.5); _ok("rond : fermé, sans s'accroupir ni tirer (gâchette tenue)", not inv.ouvert and not inv.visible and not j.accroupi and j.munitions[0] == m); _axe(JOY_AXIS_TRIGGER_RIGHT, 0.0); await _t(0.3)
	if sol.size() > 0: await _viser_point(sol[0].global_position + Vector3(0, 0.03, 0)); await _t(0.2); _ok("objet au sol : texte d'action", j.interface._action_txt.text == "Prendre : Tissu" and j.interface._action.visible, j.interface._action_txt.text); await _tape(JOY_BUTTON_Y); await _t(0.1); _ok("objet repris", j.compter("tissu") == av and get_tree().get_nodes_in_group("objets_au_sol").is_empty())
	await _tape(JOY_BUTTON_BACK); _ok("Create : sac ouvert", inv.ouvert); await _tape(JOY_BUTTON_BACK); await _t(0.3); _ok("Create : refermé", not inv.ouvert); _cle(KEY_TAB, true); await _t(0.05); _cle(KEY_TAB, false); _ok("Tab : sac ouvert", inv.ouvert); _cle(KEY_ESCAPE, true); await _t(0.05); _cle(KEY_ESCAPE, false); _ok("Échap : fermé sans pause", not inv.ouvert and not get_tree().paused); await _t(0.3)
	print("== fabrication"); j.retirer_objet("tissu", j.compter("tissu")); j.ajouter_objet("tissu", 3); j.ajouter_objet("alcool", 2); j.ajouter_objet("ferraille", 1); j.ajouter_objet("poudre", 1); j.reserves[0] = 50
	await _tape(JOY_BUTTON_TOUCHPAD); await _tape(JOY_BUTTON_RIGHT_SHOULDER); _ok("R1 : Fabriquer", inv.onglet == 1 and j.objet == 0); await _tape(JOY_BUTTON_A); await _t(1.0); _ok("bandage (2 tissus)", j.compter("bandage") == 1 and j.compter("tissu") == 1)
	await _tape(JOY_BUTTON_DPAD_DOWN); await _tape(JOY_BUTTON_A); await _t(1.0); _ok("bandage propre (bandage + alcool)", j.compter("bandage_propre") == 1 and j.compter("bandage") == 0 and j.compter("alcool") == 1)
	await _tape(JOY_BUTTON_DPAD_DOWN); await _tape(JOY_BUTTON_A); await _t(1.0); _ok("cartouches (ferraille + poudre)", j.reserves[0] == 65 and j.compter("ferraille") == 0 and j.compter("poudre") == 0, j.reserves[0]); await _tape(JOY_BUTTON_DPAD_RIGHT); _ok("choix de l'arme", inv.arme_fab == 1)
	await _tape(JOY_BUTTON_DPAD_DOWN); await _tape(JOY_BUTTON_A); await _t(1.0); _ok("cocktail (alcool + tissu)", j.compter("cocktail") == 1 and j.compter("alcool") == 0 and j.compter("tissu") == 0); await _tape(JOY_BUTTON_A); await _t(1.0); _ok("refus sans matériaux", j.compter("cocktail") == 1); await _tape(JOY_BUTTON_LEFT_SHOULDER); _ok("L1 : Sac", inv.onglet == 0)
	var garde := j.sac.cases.duplicate(true); j.ajouter_objet("poudre", 500); _ok("sac plein : ajout partiel, puis 0", j.ajouter_objet("conserve", 1) == 0 and j.compter("poudre") == 35, j.compter("poudre")); j.sac.cases.assign(garde); await _tape(JOY_BUTTON_B); await _t(0.4)
	print("== soin"); j.sante = 40.0; j.ajouter_objet("bandage", 2); await _tape(JOY_BUTTON_DPAD_DOWN); _ok("flèche bas : bandage propre d'abord si très blessé", j.vue.mode == "soin" and j._soin_id == "bandage_propre", j._soin_id); await _t(1.2); _ok("la bande s'enroule", j.vue._bande.visible and j.vue._rouleau.visible and not j.vue._armes[0].visible and j.sante == 40.0); await _t(1.5); _ok("2,5 s : +75, bandage consommé", j.sante == 100.0 and j.compter("bandage_propre") == 0 and j.vue.mode == "" and j.vue.bande_posee, j.sante); await _t(0.4); _ok("l'arme revient", not j.vue.occupee() and j.vue._armes[0].visible)
	j.sante = 60.0; await _tape(JOY_BUTTON_DPAD_DOWN); await _t(0.9); m = j.munitions[0]; _axe(JOY_AXIS_TRIGGER_RIGHT, 1.0); await _t(0.1); _axe(JOY_AXIS_TRIGGER_RIGHT, 0.0); await _t(0.7); _ok("tirer interrompt le soin, rien de consommé", j.vue.mode == "" and j.sante == 60.0 and j.compter("bandage") == 2 and j.munitions[0] == m)
	await _tape(JOY_BUTTON_DPAD_DOWN); await _t(0.9); j.toucher(5.0, j.global_position, Vector3.RIGHT, "", 0.0); await _t(2.0); _ok("être touché interrompt le soin", j.vue.mode == "" and j.sante == 55.0 and j.compter("bandage") == 2, j.sante)
	print("== cocktail"); var inf := Cible.new(); inf.collision_layer = 4; inf.add_to_group("infectes"); _corps(Vector3(0.4, 1.7, 0.4), Vector3(0.9, 0.85, -5.3), Color(0.3, 0.3, 0.3), "chair", inf); inf.get_child(0).position.y = 0.0
	await _place(Vector3(0, 0.02, 4)); await _viser_point(Vector3(0, 0.2, -5)); await _tape(JOY_BUTTON_DPAD_RIGHT); await _t(1.0); _ok("flèche droite : cocktail allumé en main", j.vue.pret_a_lancer() and j.vue._flamme.emitting and j._feu_main.visible); await _tape(JOY_BUTTON_RIGHT_SHOULDER); await _t(0.7); _ok("R1 : rangé, rien de perdu", j.vue.mode == "" and j.compter("cocktail") == 1 and j.objet == 0)
	await _tape(JOY_BUTTON_DPAD_RIGHT); await _t(1.0); _axe(JOY_AXIS_TRIGGER_RIGHT, 1.0); await _t(0.45); _ok("R2 : lancé", get_tree().get_nodes_in_group("cocktails").size() == 1 and j.compter("cocktail") == 0); await _t(0.6); _axe(JOY_AXIS_TRIGGER_RIGHT, 0.0); _ok("la gâchette tenue ne tire pas ensuite", j.munitions[0] == m); var feu := _feu(); _ok("flammes au sol", feu != null, feu.global_position if feu else Vector3.ZERO)
	if feu:
		inf.global_position = feu.global_position + Vector3(0.8, 0.0, 0.0); await _t(2.0); var n1 := inf.recus.size(); _ok("l'infecté dans le feu reçoit toucher()", n1 >= 3 and inf.recus[n1 - 1][0] == FeuAuSol.DEGATS_INFECTE, n1); inf.global_position = Vector3(20, 0, 20); j.sante = 100.0
		await _place(feu.global_position + Vector3(0.5, 0.05, 0.6)); await _t(1.1); _ok("le joueur brûle aussi", j.sante <= 100.0 - 2 * FeuAuSol.DEGATS_JOUEUR, j.sante); await _place(Vector3(0, 0.02, 4)); await _t(0.6); pv = j.sante; await _t(1.0); _ok("hors du feu : plus de dégâts", j.sante == pv); await _t(2.0); n1 = feu.touches; inf.global_position = feu.global_position; await _t(1.2); _ok("éteint après 6 s", feu.touches == n1 and feu.age > 6.0, feu.age); await _t(2.6); _ok("nœud libéré", _feu() == null)
	inf.queue_free(); CocktailLance.lancer(self, Transform3D(Basis.IDENTITY, Vector3(0, 2, 20)), Vector3(0, 0, 1), [], 0.0); await _t(1.5); _ok("éteint par l'eau", _feu() == null and get_tree().get_nodes_in_group("cocktails").is_empty())
	print("== sauvegarde"); await _place(Vector3(2.5, 0.02, 6.0), 0.7, -0.2); j.changer(2); await _t(0.9); j.sante = 63.5; j.munitions[2] = 1; j.lampe_allumee = true; j.ajouter_objet("eau", 3); var e := j.etat(); var js := JSON.stringify(e); var lu: Dictionary = JSON.parse_string(js)
	j.sac.cases[0] = {}; j.sante = 10.0; j.munitions[2] = 2; j.lampe_allumee = false; j.changer(0); await _place(Vector3(-3, 0.02, 2)); j.restaurer(lu); await _t(0.1); _ok("etat() → JSON → restaurer()", j.global_position.distance_to(Vector3(2.5, 0.0, 6.0)) < 0.1 and absf(j._lacet - 0.7) < 0.001 and absf(j._tangage + 0.2) < 0.001 and j.sante == 63.5 and j.munitions[2] == 1 and j.lampe_allumee and j.objet == 2 and j.vue.actuelle == 2 and j.compter("eau") == 3 and j.compter("bandage") == 2, j.etat()); _ok("état identique", JSON.stringify(j.etat().sante) == JSON.stringify(e.sante) and str(j.etat().objets) == str(e.objets))
	j.restaurer({"position": "ici", "regard": [null], "sante": NAN, "munitions": [1e12, "x", -4], "reserves": {}, "objets": [["dragon", 3], 5, ["eau", 99999], null], "objet": [2], "lampe": "oui", "futur": {"a": 1}}); _ok("valeurs inconnues ignorées", j.sante == 63.5 and j.munitions[0] == 31 and j.munitions[2] == 0 and j.compter("eau") == 4 and j.objet == 2 and j.lampe_allumee, [j.munitions, j.sac.cases]); j.restaurer({}); _ok("restaurer({}) ne change rien", j.sante == 63.5 and j.compter("eau") == 4); j.lampe_allumee = false
	print("== réglages"); var bus := AudioServer.bus_count; var crees: Array[String] = []; for k: String in ["Son", "Musique"]: if AudioServer.get_bus_index(k) < 0: AudioServer.add_bus(); AudioServer.set_bus_name(AudioServer.bus_count - 1, k); crees.append(k)
	_ok("qualité à la main : automatique sur Non", j.interface.auto_qualite == false and not j.auto_qualite); j.auto_qualite = true; j.interface.regler_qualite(1); _ok("regler_qualite() garde l'automatique", j.auto_qualite and monde.q == 1)
	await _tape(JOY_BUTTON_START); var l := j.interface._lignes_valeur; _ok("lignes Son et Musique montrées si les bus existent", (l["Son"] as Control).is_visible_in_tree() and (l["Musique"] as Control).is_visible_in_tree() and l["Qualité automatique"].text.contains("Oui"))
	for i in 9: await _tape(JOY_BUTTON_DPAD_DOWN)
	var fo := get_viewport().gui_get_focus_owner() as Button; _ok("navigation jusqu'à Musique", fo and fo.text == "Musique", fo.text if fo else "?"); for i in 10: await _tape(JOY_BUTTON_DPAD_LEFT, 0.04)
	var bm := AudioServer.get_bus_index("Musique"); _ok("musique à 0 : bus muet", AudioServer.is_bus_mute(bm) and j.interface.volumes.musique == 0.0, j.interface.volumes); for i in 10: await _tape(JOY_BUTTON_DPAD_RIGHT, 0.04)
	_ok("musique à 100 %", not AudioServer.is_bus_mute(bm) and absf(AudioServer.get_bus_volume_db(bm)) < 0.01); await _tape(JOY_BUTTON_B); await _t(0.2); _ok("les bruitages passent par le bus Son", j._son_arme[0].bus == &"Son")
	for k in crees: AudioServer.remove_bus(AudioServer.get_bus_index(k))
	await _t(0.1); j.interface.ouvrir_pause(); _ok("sans bus : lignes cachées", AudioServer.bus_count != 1 or not (l["Son"] as Control).is_visible_in_tree(), bus); j.interface.fermer_pause(); await _t(0.3)
	j.changer(0); await _t(0.8); j.ajouter_objet("bandage", 1); j.sante = 50.0; j.utiliser("bandage"); await _t(0.8); j.toucher(500.0, j.global_position, Vector3.RIGHT, "", 0.0); await _t(0.2); _ok("mort pendant le soin : mains vides, sac fermé", j.vue.mode == "" and not j.sac_ouvert()); await _tape(JOY_BUTTON_TOUCHPAD); _ok("mort : le sac ne s'ouvre pas", not inv.ouvert); await _t(4.8); _ok("réapparu avec ses objets", j.vivant and j.compter("eau") == 4)
	_ok("12 objets décrits, modèle pour chacun", nb.size() == 12 and nb.all(func(k: String) -> bool: var o := ObjetsJoueur.modele(k); var b := ObjetAuSol.boite(o); o.free(); return b.size.length() > 0.02 and b.size.length() < 0.35 and ObjetsJoueur.fiche(k).texte != ""))

func _feu() -> FeuAuSol:
	for n in get_children(): if n is FeuAuSol and not n.is_queued_for_deletion(): return n
	return null

# ---------------------------------------------------------------- images

func _photo(f: String) -> void:
	await RenderingServer.frame_post_draw; get_viewport().get_texture().get_image().save_png(f); print("image ", f)

func _garnir() -> void:
	for k: Array in [["bandage", 2], ["bandage_propre", 1], ["tissu", 4], ["alcool", 2], ["ferraille", 3], ["poudre", 1], ["conserve", 2], ["eau", 1], ["cocktail", 1]]: if j.compter(k[0]) == 0: j.ajouter_objet(k[0], k[1])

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
		elif quoi == "sac" or quoi == "fab": _garnir(); j.interface.sac.ouvrir(); j.interface.sac.onglet = 0 if quoi == "sac" else 1; j.interface.sac.recette = 2; j.interface.sac.choix = 1; EntreesJoueur.manette_active = true; await _t(0.4)
		elif quoi == "soin": j.vue.soigner(c.size() > 3); await _t(float(c[2]) * 0.01)
		elif quoi == "cocktail": j.ajouter_objet("cocktail", 1); j.vue.prendre_cocktail(); await _t(1.15)
		elif quoi == "feu": await _place(Vector3(-1.5, 0.02, 2.2), 0.0, -0.10); FeuAuSol.allumer(self, Vector3(-1.5, 0.1, -3.0)); _nuit(c.size() > 2); await _t(1.3)
		elif quoi == "bande": j.vue.bande_posee = true; await _t(0.1)
		elif quoi == "pause": j.interface.ouvrir_pause(); await get_tree().process_frame
		elif quoi == "action": await _place(Vector3(3.0, 0.02, 4.0)); await _viser_point(levier.position); j.message("On dirait qu'il reste des munitions.", 3.0); j.objectif("Trouver la radio du camp"); await _t(0.5)
		if quoi.begins_with("gros"): await _gros(k, d, c); continue
		for i in (0 if quoi.ends_with("tir") or quoi in ["tirvise", "crosse"] else 3): await get_tree().process_frame
		await _photo("%s/%s.png" % [d, k]); _axe(JOY_AXIS_TRIGGER_LEFT, 0.0); _axe(JOY_AXIS_LEFT_Y, 0.0); j.lampe_allumee = false; _nuit(false); j.vue.annuler_recharge(); j.vue._course = 0.0; if j.interface.pause_ouverte(): j.interface.fermer_pause()
		j.interface.sac.fermer(); j.vue.liberer_mains(true); j.vue.bande_posee = false; if _feu(): _feu().queue_free()
		await _t(0.5)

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
