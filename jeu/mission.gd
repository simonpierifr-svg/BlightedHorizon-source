class_name Mission
extends Node3D
## « Dernier signal » : joue les étapes de recit.gd une par une. Toujours un objectif, un repère, un rappel, un point de reprise.

signal etape_changee(e: int)
signal film_fini

var monde: Node3D
var joueur: Node3D
var meute: Node
var etape: int = 0
var tues: int = 0
var morts: int = 0
var duree: float = 0.0
var radio: RadioCamp
var guide: Guidage
var film: Cinematique
var lecture: LectureFeuille
var _t: float = 0.0
var _vague: int = 0
var _replique: int = 0
var _fusee: Node3D
var _suivis: Dictionary = {}
var _tension: AudioStreamPlayer
var _verif: float = 0.0
var _fin: CanvasLayer
var _absent: bool = false
var _pris: Array = []
var _t_enreg: float = 0.0
var _quete: Dictionary = {}          ## id de l'étape -> objet posé dans le monde
var _dits: Array = []                ## paroles en attente : [texte, durée]
var _t_dit: float = 0.0
var _mieux: float = 1e9
var _t_perdu: float = 0.0
var _tues_debut: int = 0
var _reprise_ici: Variant = null     ## où l'on revient après une mort
var _change: bool = false

func e() -> Dictionary:
	return Recit.ETAPES[etape]

func id() -> String:
	return str(e()["id"])

func finie() -> bool:
	return id() == "fin"

func a_pris(quoi: String) -> bool:
	return quoi in _pris

func lancer(monde_: Node3D, joueur_: Node3D, meute_: Node, reprise: Dictionary = {}) -> void:
	_pris = (reprise.get("pris", []) as Array).duplicate()
	monde = monde_
	joueur = joueur_
	meute = meute_
	guide = Guidage.new()
	guide.name = "Guidage"
	add_child(guide)
	guide.lancer(monde, joueur)
	_poser()
	if joueur.has_signal("mort"):
		joueur.connect("mort", func() -> void:
			morts += 1
			_dits.clear())
	if joueur.has_signal("reapparu"):
		joueur.connect("reapparu", _revenir)
	_tension = AudioStreamPlayer.new()
	_tension.stream = load("res://sons/music/Tension.ogg")
	_tension.volume_db = -40.0
	add_child(_tension)
	tues = int(reprise.get("tues", 0))
	morts = int(reprise.get("morts", 0))
	duree = float(reprise.get("duree", 0.0))
	var i := 0 if reprise.is_empty() else _etape_de(reprise)
	if i >= Recit.rang("ponton"):
		radio.allumer()
		_allumer_fusee()
	_aller(i, 0.5 if i > 0 else 1.0)

# ------------------------------------------------------------------ sauvegarde
## L'appel reprend au moment de le lancer. « etape », « batterie » et « fusible » gardent le sens qu'ils avaient en version 2.
func etat() -> Dictionary:
	var i := "appel" if id() == "tenir" else id()
	return {"recit": i, "etape": etape, "batterie": a_pris("batterie"), "fusible": a_pris("fusible"), "tues": tues, "morts": morts, "duree": duree, "pris": _pris.duplicate()}

## Retrouve l'étape, y compris dans une partie commencée avec la version 2.
func _etape_de(d: Dictionary) -> int:
	if d.has("recit"):
		return Recit.rang(str(d["recit"]))
	var bat := bool(d.get("batterie", false))
	var fus := bool(d.get("fusible", false))
	match int(d.get("etape", 0)):
		0:
			return 0
		1:
			return Recit.rang("retour" if bat and fus else ("falaise" if bat else "convoi"))
		2, 3:
			return Recit.rang("appel")
	return Recit.rang("ponton")

func _enregistrer() -> void:
	if finie() or id() == "tenir" or film or not joueur.has_method("etat") or joueur.get("vivant") == false:
		return
	var d := {"mission": etat(), "joueur": joueur.call("etat")}
	if Casse.moi and is_instance_valid(Casse.moi):
		d["casse"] = Casse.moi.etat()
	Sauvegarde.ecrire(d)

# ------------------------------------------------------------------ objets posés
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
		o.add_to_group("poses")
	o.global_transform = t

## Objet qui ne se ramasse qu'une fois par partie.
func _ramassable(nom: String, o: ObjetMission, t: Transform3D, d: Vector3) -> void:
	if nom in _pris:
		o.free()
		return
	o.utilise.connect(func(_j: Node3D) -> void:
		_pris.append(nom)
		_enregistrer.call_deferred())
	_mettre(o, t, d, true)

static func _v(l: Array) -> Vector3:
	return Vector3(l[0], 0, l[1])

func _pose_de(s: Dictionary) -> Transform3D:
	if s.get("abri", false):
		var d: Array = s.get("dec", [0.0, 0.0])
		return Transform3D(Basis(), _lieu("colline").origin + Vector3(d[0], 0.9, -1.0 + d[1]))
	if s.has("pos"):
		var p: Array = s["pos"]
		return Transform3D(Basis(), Vector3(p[0], _sol(p[0], p[1]), p[1]))
	var t := _lieu(s["lieu"])
	return t.translated_local(_v(s["dec"]))

func _sol(x: float, z: float) -> float:
	return float(monde.call("hauteur", x, z)) if monde.has_method("hauteur") else 0.0

func _poser() -> void:
	radio = RadioCamp.poste()
	radio.actif = false
	radio.utilise.connect(_radio)
	_mettre(radio, _lieu("radio"))
	AccessoiresRecit.abri(self, _lieu("colline").origin, _sol)
	for s: Dictionary in Recit.ETAPES:
		if s["type"] != "objet" or str(s["id"]) in _pris and not s.get("rester", false):
			continue
		var o := AccessoiresRecit.objet(s["objet"], s["action"])
		o.a_prendre = not s.get("rester", false) and s["objet"] != "papier"
		o.actif = false
		o.utilise.connect(func(_j: Node3D) -> void: _objet_pris(s))
		_mettre(o, _pose_de(s), Vector3.ZERO, true)
		_quete[s["id"]] = o
	for l: Array in Recit.MUNITIONS:
		var m := ObjetMission.creer("ammo_box", "Prendre les munitions", Vector3(0.1, 0.2, 0.28))
		m.utilise.connect(func(_j: Node3D) -> void: _munitions([[l[2], l[3]]]))
		_ramassable("munitions_%s" % l[0], m, _lieu(l[0]), _v(l[1]))
	for l: Array in Recit.TROUSSES:
		var s := ObjetMission.creer("medical_box", "Se soigner", Vector3(0.52, 0.2, 0.36))
		s.utilise.connect(func(j: Node3D) -> void:
			if j.has_method("soigner"):
				j.call("soigner", 60.0))
		_ramassable("trousse_%s" % l[0], s, _lieu(l[0]), _v(l[1]))
	for l: Array in Recit.FEUILLES:
		var o := AccessoiresRecit.objet("papier", "Lire la feuille")
		o.a_prendre = false
		o.utilise.connect(func(_j: Node3D) -> void: _lire(l[0]))
		_mettre(o, _lieu(l[1]), _v(l[2]), true)
	if joueur.has_method("ajouter_objet"):
		_butin()

func _munitions(l: Array) -> void:
	var t: PackedStringArray = []
	for m: Array in l:
		if joueur.has_method("ajouter_munitions"):
			joueur.call("ajouter_munitions", m[0], m[1])
		t.append("+%d cartouches, %s" % [m[1], str(m[0]).replace("fusil_assaut", "fusil d'assaut").replace("fusil_pompe", "fusil de chasse")])
	_dire("\n".join(t), 2.5)

func _butin() -> void:
	for i in Recit.BUTIN.size():
		var l: Array = Recit.BUTIN[i]
		var nom := "butin_%d" % i
		if nom in _pris:
			continue
		var o := ObjetAuSol.creer(l[2], l[3])
		o.freeze = true
		o.tree_exiting.connect(func() -> void:
			if o.nombre <= 0:
				if not _pris.any(func(x: Variant) -> bool: return str(x).begins_with("butin")):
					guide.apprendre([["sac", "Ouvrir le sac"]])
				_pris.append(nom)
				_enregistrer.call_deferred())
		_mettre(o, _lieu(l[0]), _v(l[1]), true)

# ------------------------------------------------------------------ paroles et lecture
func _dire(t: String, d: float) -> void:
	d = Voix.duree(t, d)
	_t_dit = d + 0.3
	Voix.dire(t)
	if joueur and joueur.has_method("message"):
		joueur.call("message", t, d)

func _dialogue(l: Array) -> void:
	_dits.append_array(l)

func _lire(cle: String, apres: Callable = Callable()) -> void:
	if lecture:
		return
	Voix.taire()
	lecture = LectureFeuille.new()
	add_child(lecture)
	lecture.fermee.connect(func() -> void:
		lecture = null
		if apres.is_valid():
			apres.call())
	lecture.ouvrir(Recit.LECTURES[cle][0], Recit.LECTURES[cle][1], joueur)

# ------------------------------------------------------------------ déroulement
func _aller(i: int, vite: float = 0.0) -> void:
	# ce que le joueur a déjà (partie reprise de la version 2) n'est pas redemandé
	while Recit.ETAPES[i]["type"] == "objet" and str(Recit.ETAPES[i]["id"]) in _pris:
		i += 1
	var avant: int = e()["ch"]
	etape = i
	_t = 0.0
	_vague = 0
	_replique = 0
	_change = false
	_absent = false
	_mieux = 1e9
	_t_perdu = 0.0
	_tues_debut = tues
	var s := e()
	var type: String = s["type"]
	if type == "fin":
		guide.effacer()
		_terminer()
		etape_changee.emit(i)
		return
	if joueur.get("vivant") != false:
		_reprise_ici = joueur.global_transform
	_dits.clear()
	_dialogue(s.get("dit", []))
	if joueur.has_method("objectif"):
		joueur.call("objectif", s["objectif"])
	for k: String in _quete:
		if is_instance_valid(_quete[k]):
			(_quete[k] as ObjetMission).actif = k == id()
	radio.actif = type == "radio"
	radio.texte = str(s.get("action", ""))
	match type:
		"aller":
			guide.viser(_but(), false, float(s["r"]))
		"objet":
			guide.suivre(_quete.get(id()))
		"radio":
			guide.suivre(radio)
		_:
			guide.effacer()
	if type == "combat" and meute and meute.has_method("vague"):
		meute.call("vague", joueur.global_position, int(s["nombre"]))
	if int(s["ch"]) != avant or i == 0 or vite > 0.0:
		guide.chapitre(int(s["ch"]), Recit.CHAPITRES[s["ch"]])
	match id():
		"depart":
			guide.apprendre([["avancer", "Marcher"], ["regarder", "Regarder"], ["courir", "Courir"], ["accroupir", "S'accroupir, faire moins de bruit"]])
		"mot":
			guide.apprendre([["interagir", "Ramasser, lire, utiliser"]])
		"attaque":
			guide.apprendre([["viser", "Viser"], ["tirer", "Tirer"], ["recharger", "Recharger"], ["crosse", "Coup de crosse"], ["objet_suivant", "Changer d'arme"]])
		"sentier":
			guide.apprendre([["lampe", "Allumer la lampe"], ["soigner", "Se soigner"]])
	if s.has("heure"):
		_soiree(s["heure"], vite)
	_enregistrer.call_deferred()
	etape_changee.emit(i)

func _but() -> Vector3:
	return _pose_de(e()).origin

## Étape réussie : dernières paroles, film s'il y en a un, puis la suite.
func _reussie() -> void:
	if _change:
		return
	_change = true
	var s := e()
	if s.has("cine") and ScenesHistoire.FILMS.has(s["cine"]):
		await filmer(s["cine"])
	var suite: Array = s.get("dit_fin", [])
	_aller(etape + 1)
	_dits = suite + _dits

func filmer(nom: String) -> void:
	guide.visible = false
	_dits.clear()
	Voix.taire()
	if joueur.has_method("message"):
		joueur.call("message", "", 0.0)
	joueur.set("actif", false)
	film = Cinematique.new()
	add_child(film)
	film.evenement.connect(_evenement)
	film.lancer(monde, joueur, ScenesHistoire.FILMS[nom], "" if nom == "fin" else ScenesHistoire.MUSIQUES.get(nom, ""))
	await film.finie
	film = null
	if nom != "fin":
		# le bouton qui passe le film ne doit pas faire sauter le joueur
		while InputMap.has_action("sauter") and (Input.is_action_pressed("sauter") or Input.is_action_pressed("pause")):
			await get_tree().process_frame
		await get_tree().process_frame
		joueur.set("actif", true)
		guide.visible = true
	film_fini.emit()

func _evenement(nom: String) -> void:
	match nom:
		"radio":
			radio.allumer()
		"fusee":
			_allumer_fusee()
		"bateau":
			AccessoiresRecit.bateau(self, _lieu("ponton").origin + Vector3(-27.0, 0.0, 3.5))
		"elise":
			var p := _lieu("ponton").origin + Vector3(12.0, 0.0, -2.0)
			film.montrer({"modele": "Femme", "de": ["sol", p.x, 0.0, p.z], "face": ["ponton", -30.0, 0.0, 3.0]})

func _objet_pris(s: Dictionary) -> void:
	if str(s["id"]) != id() or _change:
		return
	_pris.append(s["id"])
	if s.has("munitions"):
		_munitions(s["munitions"])
	if s["id"] == "bande":
		AccessoiresRecit.tourner(_quete["bande"])
	if s.has("lire"):
		_lire(s["lire"], _reussie)
	else:
		_reussie()

func _radio(_j: Node3D) -> void:
	if e()["type"] == "radio" and not _change:
		_reussie()

## Le soir tombe avec la mission : heure visée, durée du passage, pluie.
func _soiree(h: Array, vite: float) -> void:
	if monde.has_method("aller_heure"):
		monde.call("aller_heure", h[0], vite if vite > 0.0 else h[1])
	if monde.has_method("pluie"):
		monde.call("pluie", h[2])

## Après une mort : retour au début de l'étape, pas au début de l'île. L'appel est à relancer.
func _revenir() -> void:
	if finie():
		return
	if meute and "vivants" in meute:
		for v: Node3D in (meute.get("vivants") as Array).duplicate():
			if is_instance_valid(v) and (v.has_meta("vague") or _reprise_ici != null and v.global_position.distance_to((_reprise_ici as Transform3D).origin) < 25.0):
				(meute.get("vivants") as Array).erase(v)
				v.queue_free()
		if "_vague_reste" in meute:
			meute.set("_vague_reste", 0)
		if "_file" in meute:
			meute.set("_file", (meute.get("_file") as Array).filter(func(f: Array) -> bool: return f[1] == null))
	if _reprise_ici != null and joueur.has_method("teleporter"):
		joueur.call("teleporter", _reprise_ici)
	if id() == "tenir":
		radio.eteindre()
		_tension.stop()
		_aller(Recit.rang("appel"))
		_dits = [["Le poste a sauté. Il faut relancer l'appel.", 4.0]]
	elif e()["type"] == "combat":
		_aller(etape)

func _process(delta: float) -> void:
	if joueur == null or finie() or film or _change:
		return
	duree += delta
	var s := e()
	_t_dit -= delta
	if _t_dit <= 0.0 and not _dits.is_empty() and joueur.get("vivant") != false:
		var x: Array = _dits.pop_front()
		_dire(x[0], x[1])
	# l'appel n'avance que si le joueur tient vraiment le camp
	var absent: bool = s["type"] == "tenir" and _loin(_lieu("camp").origin) > Recit.RAYON_CAMP
	if absent != _absent:
		_absent = absent
		_dire("Le signal faiblit. Revenez au camp." if absent else "Signal rétabli.", 4.0)
		if absent:
			guide.viser(_lieu("camp").origin, false, 8.0)
		else:
			guide.effacer()
	if not absent:
		_t += delta
	_verif -= delta
	if _verif <= 0.0:
		_verif = 0.25
		_controler(s)
	if s["type"] == "tenir":
		_tenir()

func _controler(s: Dictionary) -> void:
	_t_enreg += 0.25
	if _t_enreg >= 45.0 and _calme():
		_t_enreg = 0.0
		_enregistrer()
	for i: Node in get_tree().get_nodes_in_group("infectes"):
		if not _suivis.has(i.get_instance_id()) and i.has_signal("tue"):
			_suivis[i.get_instance_id()] = true
			i.connect("tue", func(_a: Variant = null, _b: Variant = null) -> void: tues += 1)
	if joueur.get("vivant") == false:
		Voix.taire()
		return
	var p := joueur.global_position
	for r: Array in Recit.REMARQUES:
		var nom := "r_" + str(r[0])
		if not nom in _pris and etape >= Recit.rang(r[4]) and etape <= Recit.rang(r[5]) and Vector2(p.x - r[1], p.z - r[2]).length() < r[3]:
			_pris.append(nom)
			_dialogue([[r[6], 5.0]])
	for o: Array in Recit.ONDES:
		if o[1] == s["id"] and _t >= float(o[2]) and _dits.is_empty() and not o[0] in _pris:
			_pris.append(o[0])
			_dialogue([[o[3], 7.0]])
			break
	match s["type"]:
		"aller":
			if _loin(_but()) < float(s["r"]) and (not s.has("cine") or _calme(12.0) or _loin(_but()) < float(s["r"]) * 0.4):
				_reussie()
				return
		"combat":
			if tues - _tues_debut >= int(s["nombre"]) or _t >= float(s["duree"]) or _loin(_but()) > float(s["fuite"]):
				_reussie()
				return
	# sans progrès pendant une minute, on redit où aller
	if s["type"] in ["tenir", "combat"]:
		return
	var d := guide.reste()
	if d < _mieux - 4.0:
		_mieux = d
		_t_perdu = 0.0
	else:
		_t_perdu += 0.25
	if _t_perdu >= 60.0 and _dits.is_empty():
		_t_perdu = 0.0
		_mieux = d
		guide.insister()
		_dire(s.get("rappel", s["objectif"]), 7.0)

func _tenir() -> void:
	if _t > 0.0 and not _tension.playing:
		_tension.volume_db = -40.0
		_tension.play()
		create_tween().tween_property(_tension, "volume_db", -9.0, 6.0)
	guide.jauge("Appel en cours", _t / Recit.DUREE_APPEL)
	if _vague < Recit.VAGUES.size() and _t >= float(Recit.VAGUES[_vague][0]):
		if meute and meute.has_method("vague"):
			meute.call("vague", _lieu("camp").origin, int(Recit.VAGUES[_vague][1]))
		_vague += 1
	if _replique < Recit.REPLIQUES.size() and _t >= float(Recit.REPLIQUES[_replique][0]):
		_dire(Recit.REPLIQUES[_replique][1], 6.0)
		# la sirène promise par Morel monte au loin, au nord
		if str(Recit.REPLIQUES[_replique][1]).begins_with("Morel"):
			var so := AudioStreamPlayer.new()
			so.stream = load("res://sons/histoire/sirene.ogg")
			so.volume_db = -13.0
			so.finished.connect(so.queue_free)
			add_child(so)
			create_tween().tween_callback(so.play).set_delay(8.0)
		_replique += 1
	if _t >= Recit.DUREE_APPEL and joueur.get("vivant") != false:
		guide.jauge("", 0.0)
		create_tween().tween_property(_tension, "volume_db", -20.0, 8.0)
		_change = true
		await filmer("fusee")
		_aller(etape + 1)

## Aucun infecté debout près du joueur : on n'enregistre pas, et on ne filme pas, une situation perdue.
func _calme(r: float = 25.0) -> bool:
	for i: Node in get_tree().get_nodes_in_group("infectes"):
		if i is Node3D and (i as Node3D).global_position.distance_to(joueur.global_position) < r and not ("etat" in i and i.has_method("nom_etat") and str(i.call("nom_etat")) == "mort"):
			return false
	return true

func _loin(p: Vector3) -> float:
	var a := p - joueur.global_position
	return Vector2(a.x, a.z).length() + maxf(absf(a.y) - 4.0, 0.0)

func _allumer_fusee() -> void:
	if _fusee:
		return
	_fusee = FuseeDetresse.creer()
	_mettre(_fusee, _lieu("ponton"), Vector3(0, 0.1, -0.6))

func _terminer() -> void:
	Sauvegarde.effacer()
	_tension.stop()
	var th := AudioStreamPlayer.new()
	th.stream = load(ScenesHistoire.FIN)
	th.volume_db = -5.0
	add_child(th)
	th.play()
	_fin = CanvasLayer.new()
	_fin.layer = 90
	_fin.process_mode = Node.PROCESS_MODE_ALWAYS
	var fond := ColorRect.new()
	fond.color = Color(0.015, 0.018, 0.018)
	fond.set_anchors_preset(Control.PRESET_FULL_RECT)
	_fin.add_child(fond)
	var v := VBoxContainer.new()
	v.set_anchors_preset(Control.PRESET_CENTER)
	v.grow_horizontal = Control.GROW_DIRECTION_BOTH
	v.grow_vertical = Control.GROW_DIRECTION_BOTH
	v.add_theme_constant_override("separation", 14)
	fond.add_child(v)
	@warning_ignore("integer_division")
	var minutes := int(duree) / 60
	for l: Array in [["Dernier signal", 52, Color(0.88, 0.84, 0.76)], ["Onze réponses. Élise n'a pas répondu.", 22, Color(0.62, 0.6, 0.55)], ["%d min %02d s     %d infectés abattus     %d mort%s" % [minutes, int(duree) % 60, tues, morts, "s" if morts > 1 else ""], 20, Color(0.5, 0.5, 0.46)]]:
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
	v.modulate.a = 0.0
	var f := create_tween()
	f.tween_property(v, "modulate:a", 1.0, 1.5)
	f.tween_callback(func() -> void:
		r.disabled = false
		q.disabled = false
		r.grab_focus())
