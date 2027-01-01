class_name Mission
extends Node3D
## « Dernier signal » : trouver la batterie et le fusible, rallumer la radio du camp, tenir, rejoindre le ponton.

signal etape_changee(e: int)
enum Etape { REJOINDRE, CHERCHER, APPEL, TENIR, PARTIR, FINI }

const DUREE_APPEL := 90.0
const RAYON_CAMP := 45.0
const VAGUES: Array = [[1.0, 5], [30.0, 6], [60.0, 8]]
const REPLIQUES: Array = [
	[2.0, "Radio : « …ici le Vigilant, bateau de pêche… répétez… »"],
	[14.0, "Radio : « On passe entre deux patrouilles de la Garde. Ne coupez pas. »"],
	[27.0, "Le bruit les attire. Tenez le camp."],
	[48.0, "Radio : « Deux minutes de mer. Tenez encore. »"],
	[72.0, "Radio : « Position confirmée. Rejoignez le ponton. »"]]

var monde: Node3D
var joueur: Node3D
var meute: Node
var etape: int = Etape.REJOINDRE
var batterie: bool = false
var fusible: bool = false
var tues: int = 0
var morts: int = 0
var duree: float = 0.0
var radio: RadioCamp
var _t: float = 0.0
var _vague: int = 0
var _replique: int = 0
var _fusee: Node3D
var _suivis: Dictionary = {}
var _tension: AudioStreamPlayer
var _verif: float = 0.0
var _fin: CanvasLayer
var _absent: bool = false
var _cam_fin: Camera3D
var _pris: Array = []
var _reprise: Dictionary = {}
var _t_enreg: float = 0.0

func lancer(monde_: Node3D, joueur_: Node3D, meute_: Node, reprise: Dictionary = {}) -> void:
	_reprise = reprise
	_pris = (reprise.get("pris", []) as Array).duplicate()
	monde = monde_
	joueur = joueur_
	meute = meute_
	_poser()
	if joueur.has_signal("mort"):
		joueur.connect("mort", func() -> void: morts += 1)
	_tension = AudioStreamPlayer.new()
	_tension.stream = load("res://sons/music/Tension.ogg")
	_tension.volume_db = -40.0
	add_child(_tension)
	if _reprise.is_empty():
		_dire("Trois jours sans message. Le camp avait une radio.", 6.0)
		_annonce()
	else:
		_restaurer()

## Étape enregistrée : tenir le camp reprend à « lancer l'appel ».
func etat() -> Dictionary:
	return {"etape": mini(etape, Etape.APPEL) if etape <= Etape.TENIR else Etape.PARTIR, "batterie": batterie, "fusible": fusible, "tues": tues, "morts": morts, "duree": duree, "pris": _pris.duplicate()}

func _restaurer() -> void:
	batterie = bool(_reprise.get("batterie", false))
	fusible = bool(_reprise.get("fusible", false))
	tues = int(_reprise.get("tues", 0))
	morts = int(_reprise.get("morts", 0))
	duree = float(_reprise.get("duree", 0.0))
	var e := clampi(int(_reprise.get("etape", 0)), 0, Etape.PARTIR)
	if e == Etape.TENIR:
		e = Etape.APPEL
	if e == Etape.APPEL:
		radio.texte = "Lancer l'appel"
	elif e == Etape.PARTIR:
		radio.actif = false
		radio.allumer()
		_allumer_fusee()
	_dire("Partie reprise.", 3.0)
	_aller(e, 0.5)

func _enregistrer() -> void:
	if etape == Etape.FINI or etape == Etape.TENIR or not joueur.has_method("etat") or joueur.get("vivant") == false:
		return
	Sauvegarde.ecrire({"mission": etat(), "joueur": joueur.call("etat")})

## Pose un objet à ramasser une seule fois par partie, identifié par son nom.
func _ramassable(id: String, o: ObjetMission, t: Transform3D, d: Vector3) -> void:
	if id in _pris:
		o.free()
		return
	o.utilise.connect(func(_j: Node3D) -> void:
		_pris.append(id)
		_enregistrer.call_deferred())
	_mettre(o, t, d, true)

## Le soir tombe avec la mission : heure visée et durée du passage, pluie pendant l'appel.
const SOIREE: Dictionary = {Etape.REJOINDRE: [19.0, 1.0, 0.0], Etape.CHERCHER: [20.3, 240.0, 0.0], Etape.APPEL: [21.0, 60.0, 0.0], Etape.TENIR: [22.6, 75.0, 0.7], Etape.PARTIR: [23.0, 40.0, 0.25]}

func _soiree(vite: float) -> void:
	if monde == null or not SOIREE.has(etape):
		return
	var s: Array = SOIREE[etape]
	if monde.has_method("aller_heure"):
		monde.call("aller_heure", s[0], vite if vite > 0.0 else s[1])
	if monde.has_method("pluie"):
		var de := float(monde.get("pluie_actuelle")) if "pluie_actuelle" in monde else 0.0
		if not is_equal_approx(de, s[2]):
			create_tween().tween_method(func(v: float) -> void: monde.call("pluie", v), de, float(s[2]), vite if vite > 0.0 else 18.0)

func _lieu(n: String) -> Transform3D:
	return monde.call("lieu", n) as Transform3D

func _mettre(o: Node3D, t: Transform3D, decalage: Vector3 = Vector3.ZERO, sol: bool = false) -> void:
	add_child(o)
	t.origin += t.basis * decalage
	if sol:
		var r := PhysicsRayQueryParameters3D.create(t.origin + Vector3.UP * 1.2, t.origin + Vector3.DOWN * 3.0, 1)
		var c := get_world_3d().direct_space_state.intersect_ray(r)
		if c:
			t.origin = c.position
	o.global_transform = t

func _poser() -> void:
	radio = RadioCamp.poste()
	radio.texte = "Examiner la radio"
	radio.utilise.connect(_radio)
	_mettre(radio, _lieu("radio"))
	var b := ObjetMission.creer("bh_batterie", "Prendre la batterie", Vector3(0.26, 0.23, 0.2))
	b.utilise.connect(func(_j: Node3D) -> void:
		batterie = true
		_dire("Batterie chargée. Elle tiendra une heure, pas plus.", 4.0)
		_annonce())
	_ramassable("batterie", b, _lieu("route"), Vector3.ZERO)
	var f := ObjetMission.creer("bh_fusible", "Prendre le fusible", Vector3(0.1, 0.05, 0.05))
	f.utilise.connect(func(_j: Node3D) -> void:
		fusible = true
		_dire("Un fusible intact. Le tableau de l'étage servait encore.", 4.0)
		_annonce())
	_ramassable("fusible", f, _lieu("maison_etage"), Vector3.ZERO)
	for l: Array in [["camp", Vector3(1.6, 0, 1.2), "fusil_assaut", 60], ["maison", Vector3(0.8, 0, 0.6), "fusil_pompe", 12], ["route", Vector3(1.3, 0, 1.0), "pistolet", 30], ["ponton", Vector3(0.5, 0, 0.8), "fusil_assaut", 30]]:
		var arme: String = l[2]
		var n: int = l[3]
		var m := ObjetMission.creer("ammo_box", "Prendre les munitions", Vector3(0.1, 0.2, 0.28))
		m.utilise.connect(func(j: Node3D) -> void:
			if j.has_method("ajouter_munitions"):
				j.call("ajouter_munitions", arme, n)
			_dire("+%d cartouches, %s" % [n, arme.replace("fusil_assaut", "fusil d'assaut").replace("fusil_pompe", "fusil de chasse")], 2.5))
		_ramassable("munitions_%s" % l[0], m, _lieu(l[0]), l[1])
	for l: Array in [["camp", Vector3(-1.5, 0, 1.4)], ["maison_etage", Vector3(0.9, 0, 0.5)]]:
		var s := ObjetMission.creer("medical_box", "Se soigner", Vector3(0.52, 0.2, 0.36))
		s.utilise.connect(func(j: Node3D) -> void:
			if j.has_method("soigner"):
				j.call("soigner", 60.0))
		_ramassable("trousse_%s" % l[0], s, _lieu(l[0]), l[1])
	_butin()

## Objets du sac posés sur l'île : [lieu, décalage, objet, nombre]
const BUTIN: Array = [
	["route", Vector3(1.3, 0, 0.6), "ferraille", 2], ["route", Vector3(-1.2, 0, 1.6), "tissu", 2], ["route", Vector3(0.7, 0, -1.6), "eau", 1],
	["camp", Vector3(1.8, 0, 1.6), "tissu", 2], ["camp", Vector3(-2.1, 0, -0.6), "conserve", 1], ["camp", Vector3(2.4, 0, -0.9), "alcool", 1], ["camp", Vector3(0.9, 0, 2.6), "poudre", 1],
	["maison", Vector3(0.9, 0, -0.7), "conserve", 2], ["maison", Vector3(-1.0, 0, -0.9), "alcool", 1], ["maison_etage", Vector3(-0.7, 0, 0.5), "tissu", 2], ["maison_etage", Vector3(0.5, 0, -0.6), "poudre", 1],
	["ponton", Vector3(0.45, 0, 1.6), "ferraille", 1],
]
## Mots laissés par les disparus : [lieu, décalage, texte]
const MOTS: Array = [
	["route", Vector3(0.9, 0, 1.3), "« Ils ont fermé la route sans rien expliquer. Je laisse la batterie. Si tu lis ça, évite les phares la nuit. »"],
	["maison_etage", Vector3(-0.3, 0, -0.5), "« Papa dit que la radio du camp marche encore. Il manque juste un fusible. Il est parti hier. »"],
	["camp", Vector3(-0.7, 0, 2.2), "« Jour 9. Le bateau passera si quelqu'un répond. Tenez le camp le temps de l'appel, puis courez au ponton. »"],
]

func _butin() -> void:
	for i in MOTS.size():
		var l: Array = MOTS[i]
		var o := ObjetMission.creer("", "Lire le mot", Vector3(0.24, 0.05, 0.3), false)
		var f := MeshInstance3D.new()
		var q := BoxMesh.new()
		q.size = Vector3(0.15, 0.003, 0.21)
		var ma := StandardMaterial3D.new()
		ma.albedo_color = Color(0.72, 0.67, 0.55)
		ma.roughness = 0.95
		q.material = ma
		f.mesh = q
		f.position.y = 0.004
		f.rotation.y = 0.5 + i
		o.add_child(f)
		var texte: String = l[2]
		o.utilise.connect(func(_j: Node3D) -> void: _dire(texte, 9.0))
		_mettre(o, _lieu(l[0]), l[1], true)
	if not joueur.has_method("ajouter_objet"):
		return
	for i in BUTIN.size():
		var l: Array = BUTIN[i]
		var id := "butin_%d" % i
		if id in _pris:
			continue
		var o := ObjetAuSol.creer(l[2], l[3])
		o.freeze = true
		o.tree_exiting.connect(func() -> void:
			if o.nombre <= 0:
				if not _pris.any(func(x: Variant) -> bool: return str(x).begins_with("butin")):
					_dire("Pavé tactile ou Tab : ouvrir le sac.", 5.0)
				_pris.append(id)
				_enregistrer.call_deferred())
		_mettre(o, _lieu(l[0]), l[1], true)

func _dire(t: String, d: float) -> void:
	if joueur and joueur.has_method("message"):
		joueur.call("message", t, d)

func _annonce() -> void:
	var t := ""
	match etape:
		Etape.REJOINDRE:
			t = "Rejoindre le camp militaire"
		Etape.CHERCHER:
			var l: PackedStringArray = []
			if not batterie:
				l.append("une batterie, dans une épave sur la route")
			if not fusible:
				l.append("un fusible, à l'étage de la maison")
			t = "Trouver " + " et ".join(l) if l.size() > 0 else "Retourner à la radio du camp"
		Etape.APPEL:
			t = "Lancer l'appel"
		Etape.TENIR:
			t = "Tenir le camp pendant l'appel"
		Etape.PARTIR:
			t = "Rejoindre le ponton"
	if joueur and joueur.has_method("objectif"):
		joueur.call("objectif", t)

func _aller(e: int, vite: float = 0.0) -> void:
	etape = e
	_t = 0.0
	_annonce()
	_soiree(vite)
	_enregistrer.call_deferred()
	etape_changee.emit(e)

func _radio(_j: Node3D) -> void:
	match etape:
		Etape.REJOINDRE, Etape.CHERCHER:
			if batterie and fusible:
				radio.texte = "Lancer l'appel"
				_dire("Batterie branchée, fusible en place. Dès l'appel, ils entendront tout.", 5.0)
				_aller(Etape.APPEL)
			else:
				_dire("Plus de batterie, fusible grillé. Il y a une épave sur la route et un tableau électrique dans la maison.", 6.0)
				_aller(Etape.CHERCHER)
		Etape.APPEL:
			radio.actif = false
			radio.allumer()
			_vague = 0
			_replique = 0
			_tension.play()
			create_tween().tween_property(_tension, "volume_db", -9.0, 6.0)
			_aller(Etape.TENIR)

func _process(delta: float) -> void:
	if joueur == null or etape == Etape.FINI:
		return
	duree += delta
	# l'appel n'avance que si le joueur tient vraiment le camp
	var absent := etape == Etape.TENIR and _loin("camp") > RAYON_CAMP
	if absent != _absent:
		_absent = absent
		if etape == Etape.TENIR:
			_dire("Le signal faiblit. Revenez au camp." if absent else "Signal rétabli.", 4.0)
	if not absent:
		_t += delta
	_verif -= delta
	if _verif <= 0.0:
		_verif = 0.5
		_t_enreg += 0.5
		if _t_enreg >= 45.0 and _calme():
			_t_enreg = 0.0
			_enregistrer()
		for i: Node in get_tree().get_nodes_in_group("infectes"):
			if not _suivis.has(i.get_instance_id()) and i.has_signal("tue"):
				_suivis[i.get_instance_id()] = true
				i.connect("tue", func(_a: Variant = null, _b: Variant = null) -> void: tues += 1)
		if etape == Etape.REJOINDRE and _loin("camp") < 14.0:
			_dire("Personne. Le feu brûle encore.", 4.0)
			_aller(Etape.CHERCHER)
			_dire("Examinez la radio du camp.", 5.0)
		elif etape == Etape.PARTIR and _loin("ponton") < 3.5:
			_terminer()
	if etape == Etape.TENIR:
		if _vague < VAGUES.size() and _t >= float(VAGUES[_vague][0]):
			if meute and meute.has_method("vague"):
				meute.call("vague", _lieu("camp").origin, int(VAGUES[_vague][1]))
			_vague += 1
		if _replique < REPLIQUES.size() and _t >= float(REPLIQUES[_replique][0]):
			_dire(REPLIQUES[_replique][1], 6.0)
			_replique += 1
		if _t >= DUREE_APPEL:
			_allumer_fusee()
			create_tween().tween_property(_tension, "volume_db", -20.0, 8.0)
			_dire("Une fusée rouge sur le lac. Courez.", 5.0)
			_aller(Etape.PARTIR)
	if _fusee:
		(_fusee.get_child(0) as OmniLight3D).light_energy = 9.0 + 2.0 * sin(_t * 23.0) + 1.5 * sin(_t * 41.0)

## Aucun infecté debout à moins de 25 m : on n'enregistre pas une situation perdue.
func _calme() -> bool:
	for i: Node in get_tree().get_nodes_in_group("infectes"):
		if i is Node3D and (i as Node3D).global_position.distance_to(joueur.global_position) < 25.0:
			return false
	return true

func _loin(n: String) -> float:
	var a := _lieu(n).origin - joueur.global_position
	return Vector2(a.x, a.z).length() + maxf(absf(a.y) - 4.0, 0.0)

## Fusée de détresse au bout du ponton : lumière, étincelles, fumée rouge haute visible de loin.
func _allumer_fusee() -> void:
	_fusee = Node3D.new()
	_mettre(_fusee, _lieu("ponton"), Vector3(0, 0.1, -0.6))
	var l := OmniLight3D.new()
	l.light_color = Color(1.0, 0.13, 0.06)
	l.omni_range = 26.0
	l.shadow_enabled = true
	l.light_volumetric_fog_energy = 4.0
	l.position.y = 0.35
	_fusee.add_child(l)
	for fumee: bool in [true, false]:
		var p := GPUParticles3D.new()
		p.amount = 70 if fumee else 60
		p.lifetime = 11.0 if fumee else 0.5
		p.visibility_aabb = AABB(Vector3(-20, -2, -20), Vector3(40, 50, 40))
		var m := ParticleProcessMaterial.new()
		m.direction = Vector3.UP
		m.spread = 7.0 if fumee else 32.0
		m.initial_velocity_min = 1.8 if fumee else 2.0
		m.initial_velocity_max = 2.6 if fumee else 4.5
		m.gravity = Vector3(0.12, 0.05, 0.04) if fumee else Vector3(0, -6, 0)
		m.scale_min = 0.6 if fumee else 0.5
		m.scale_max = 1.1 if fumee else 1.0
		var q := QuadMesh.new()
		var s := StandardMaterial3D.new()
		s.billboard_mode = BaseMaterial3D.BILLBOARD_PARTICLES
		s.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
		s.vertex_color_use_as_albedo = true
		var deg := GradientTexture2D.new()
		deg.fill = GradientTexture2D.FILL_RADIAL
		deg.fill_from = Vector2(0.5, 0.5)
		deg.fill_to = Vector2(0.5, 0.0)
		var g := Gradient.new()
		g.set_color(0, Color(1, 1, 1, 0.5 if fumee else 1.0))
		g.set_color(1, Color(1, 1, 1, 0))
		deg.gradient = g
		s.albedo_texture = deg
		var teinte := Gradient.new()
		if fumee:
			q.size = Vector2(1, 1)
			var c := Curve.new()
			c.max_value = 6.0
			c.add_point(Vector2(0, 0.4))
			c.add_point(Vector2(1, 5.5))
			var ct := CurveTexture.new()
			ct.curve = c
			m.scale_curve = ct
			teinte.set_color(0, Color(0.75, 0.12, 0.08, 0.55))
			teinte.set_color(1, Color(0.4, 0.2, 0.18, 0.0))
			s.proximity_fade_enabled = true
		else:
			q.size = Vector2(0.025, 0.025)
			s.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
			s.emission_enabled = true
			s.emission = Color(1, 0.35, 0.15)
			s.emission_energy_multiplier = 6.0
			teinte.set_color(0, Color(1, 0.6, 0.4, 1))
			teinte.set_color(1, Color(1, 0.1, 0.05, 0))
		var tt := GradientTexture1D.new()
		tt.gradient = teinte
		m.color_ramp = tt
		q.material = s
		p.process_material = m
		p.draw_pass_1 = q
		p.position.y = 0.3
		_fusee.add_child(p)

func _terminer() -> void:
	_aller(Etape.FINI)
	Sauvegarde.effacer()
	if "actif" in joueur:
		joueur.set("actif", false)
	_filmer_fin()
	_tension.stop()
	var th := AudioStreamPlayer.new()
	th.stream = load("res://sons/histoire/theme_fin.ogg")
	th.volume_db = -5.0
	add_child(th)
	th.play()
	_fin = CanvasLayer.new()
	_fin.layer = 90
	_fin.process_mode = Node.PROCESS_MODE_ALWAYS
	var fond := ColorRect.new()
	fond.color = Color(0.015, 0.018, 0.018)
	fond.set_anchors_preset(Control.PRESET_FULL_RECT)
	fond.modulate.a = 0.0
	_fin.add_child(fond)
	var v := VBoxContainer.new()
	v.set_anchors_preset(Control.PRESET_CENTER)
	v.grow_horizontal = Control.GROW_DIRECTION_BOTH
	v.grow_vertical = Control.GROW_DIRECTION_BOTH
	v.add_theme_constant_override("separation", 14)
	fond.add_child(v)
	@warning_ignore("integer_division")
	var minutes := int(duree) / 60
	for l: Array in [["Dernier signal", 52, Color(0.88, 0.84, 0.76)], ["Le Vigilant vous a vu. Vauclair reste derrière vous.", 22, Color(0.62, 0.6, 0.55)], ["%d min %02d s     %d infectés abattus     %d mort%s" % [minutes, int(duree) % 60, tues, morts, "s" if morts > 1 else ""], 20, Color(0.5, 0.5, 0.46)]]:
		var e := Label.new()
		e.text = l[0]
		e.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
		e.add_theme_font_size_override("font_size", l[1])
		e.add_theme_color_override("font_color", l[2])
		v.add_child(e)
	var b := HBoxContainer.new()
	b.alignment = BoxContainer.ALIGNMENT_CENTER
	b.add_theme_constant_override("separation", 20)
	v.add_child(b)
	var r := Button.new()
	r.text = "Rejouer"
	r.pressed.connect(func() -> void: get_tree().reload_current_scene())
	var q := Button.new()
	q.text = "Quitter"
	q.pressed.connect(func() -> void: get_tree().quit())
	b.add_child(r)
	b.add_child(q)
	add_child(_fin)
	Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
	r.disabled = true
	q.disabled = true
	var f := create_tween()
	f.tween_interval(3.5)
	f.tween_property(fond, "modulate:a", 1.0, 2.5)
	f.tween_callback(func() -> void:
		r.disabled = false
		q.disabled = false
		r.grab_focus())

## Dernier plan : le ponton, la fusée rouge et le lac, caméra qui recule lentement.
func _filmer_fin() -> void:
	var p := _lieu("ponton").origin
	var terre := _lieu("camp").origin - p
	terre.y = 0.0
	terre = terre.normalized()
	var cote := terre.cross(Vector3.UP)
	_cam_fin = Camera3D.new()
	_cam_fin.fov = 46.0
	_cam_fin.far = 1500.0
	add_child(_cam_fin)
	_cam_fin.make_current()
	var a := p + terre * 7.0 + cote * 3.0
	var b := p + terre * 11.0 + cote * 4.0
	var placer := func(k: float) -> void:
		var o: Vector3 = a.lerp(b, k)
		o.y = maxf(float(monde.call("hauteur", o.x, o.z)), 0.0) + 2.2 + k * 0.8
		_cam_fin.look_at_from_position(o, p - terre * 20.0 + Vector3.UP * 2.5)
	placer.call(0.0)
	create_tween().tween_method(placer, 0.0, 1.0, 7.0)
