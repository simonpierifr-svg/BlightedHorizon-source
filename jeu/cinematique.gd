class_name Cinematique
extends Node3D
## Lit une scène filmée décrite par données (voir scenes.gd) dans le monde du jeu. Bandes noires, sous-titres, maintien d'un bouton pour passer.
##
## Point = ["camp", dx, h, dz] (lieu du monde + écart, h au-dessus du lieu) ou ["sol", x, h, z] (h au-dessus du terrain).
## Plan : de, a, vise, vise_a (points), focale [début, fin], duree, textes [[t0, t1, texte]], sons [[t, chemin, db]], evts [[t, nom]],
##        acteurs [{modele, de, vers, presse, face}], flou (m : tout ce qui est plus loin se trouble), net (m : le premier plan se trouble), sol (hauteur mini), heure, pluie, lampe (énergie d'appoint), coupe (sans fondu).

signal finie
signal evenement(nom: String)
const APPUI := 0.8
const Infecte := "res://infectes/infecte.tscn"

var monde: Node3D
var joueur: Node3D
var meute: Node
var plans: Array = []
var i: int = 0
var t: float = 0.0
var fini: bool = false
var passee: bool = false
var cam: Camera3D
var acteurs: Array[Node3D] = []
var _calque: CanvasLayer
var _noir: ColorRect
var _texte: Label
var _bandes: Array[ColorRect] = []
var _passer: Control
var _tenu: float = 0.0
var _montre: float = 0.0
var _arme: bool = false
var _musique: AudioStreamPlayer
var _sons: Array[AudioStreamPlayer] = []
var _faits: Dictionary = {}
var _geles: Array = []
var _avant: Dictionary = {}
var _bande: float = 0.0
var _lampe: OmniLight3D

func lancer(m: Node3D, j: Node3D, plans_: Array, musique: String = "") -> void:
	monde = m
	joueur = j
	plans = Voix.caler(plans_)
	cam = Camera3D.new()
	cam.far = 1500.0
	cam.near = 0.06
	add_child(cam)
	_lampe = OmniLight3D.new()
	_lampe.light_color = Color(0.75, 0.84, 1.0)
	_lampe.omni_range = 9.0
	_lampe.light_specular = 0.2
	_lampe.light_volumetric_fog_energy = 0.0
	_lampe.visible = false
	cam.add_child(_lampe)
	if "heure_actuelle" in m:
		_avant = {"h": m.get("heure_actuelle"), "hc": m.get("_h_cible"), "hv": m.get("_h_vit"), "p": m.get("pluie_actuelle"), "pc": m.get("_p_cible")}
	_ecran()
	_geler()
	if musique != "":
		_musique = AudioStreamPlayer.new()
		_musique.stream = load(musique)
		_musique.volume_db = -7.0
		add_child(_musique)
		_musique.play()
	_entrer()
	cam.make_current()
	_image()

func _ecran() -> void:
	_calque = CanvasLayer.new()
	_calque.layer = 80
	_calque.process_mode = Node.PROCESS_MODE_ALWAYS
	for haut: bool in [true, false]:
		var b := ColorRect.new()
		b.color = Color.BLACK
		b.mouse_filter = Control.MOUSE_FILTER_IGNORE
		b.set_anchors_preset(Control.PRESET_TOP_WIDE if haut else Control.PRESET_BOTTOM_WIDE)
		_calque.add_child(b)
		_bandes.append(b)
	_noir = ColorRect.new()
	_noir.color = Color.BLACK
	_noir.set_anchors_preset(Control.PRESET_FULL_RECT)
	_noir.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_calque.add_child(_noir)
	_texte = Label.new()
	_texte.set_anchors_preset(Control.PRESET_FULL_RECT)
	_texte.anchor_left = 0.14
	_texte.anchor_right = 0.86
	_texte.anchor_top = 0.885
	_texte.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	_texte.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	_texte.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	_texte.add_theme_color_override("font_color", Color(0.86, 0.83, 0.76))
	_calque.add_child(_texte)
	_passer = Control.new()
	_passer.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_passer.set_anchors_preset(Control.PRESET_TOP_RIGHT)
	_passer.modulate.a = 0.0
	_passer.draw.connect(_dessine_passer)
	_calque.add_child(_passer)
	add_child(_calque)
	_tailles()

func _tailles() -> void:
	var k := maxf(0.4, get_viewport().get_visible_rect().size.y / 1080.0)
	_texte.add_theme_font_size_override("font_size", int(29 * k))
	_passer.scale = Vector2.ONE * k
	_passer.position = Vector2(get_viewport().get_visible_rect().size.x - 330.0 * k, 34.0 * k)

func _dessine_passer() -> void:
	var c := Vector2(20, 24)
	Touches.dessiner(_passer, c, "sauter", 1.0)
	_passer.draw_arc(c, 24.0, -PI / 2.0, -PI / 2.0 + TAU * clampf(_tenu / APPUI, 0.0, 1.0), 40, Color(0.90, 0.87, 0.80), 3.5, true)
	_passer.draw_string(ThemeDB.fallback_font, c + Vector2(38, 8), "Maintenir pour passer", HORIZONTAL_ALIGNMENT_LEFT, -1, 21, Color(0.86, 0.83, 0.76))

## Les infectés du jeu attendent pendant le film ; ceux qui gêneraient la caméra sont masqués.
func _geler() -> void:
	for n: Node in get_tree().get_nodes_in_group("infectes"):
		if n is Node3D and n.process_mode != Node.PROCESS_MODE_DISABLED:
			_geles.append([n, n.process_mode, (n as Node3D).visible])
			n.process_mode = Node.PROCESS_MODE_DISABLED
			(n as Node3D).visible = false
	if meute and meute.process_mode != Node.PROCESS_MODE_DISABLED:
		_geles.append([meute, meute.process_mode, true])
		meute.process_mode = Node.PROCESS_MODE_DISABLED

func _degeler() -> void:
	for g: Array in _geles:
		if is_instance_valid(g[0]):
			(g[0] as Node).process_mode = g[1]
			if g[0] is Node3D:
				(g[0] as Node3D).visible = g[2]
	_geles.clear()

func point(p: Variant) -> Vector3:
	if p is Vector3:
		return p
	var a: Array = p
	if str(a[0]) == "sol":
		return Vector3(a[1], _sol(a[1], a[3]) + float(a[2]), a[3])
	return (monde.call("lieu", a[0]) as Transform3D).origin + Vector3(a[1], a[2], a[3])

func _sol(x: float, z: float) -> float:
	return maxf(float(monde.call("hauteur", x, z)), 0.0) if monde.has_method("hauteur") else 0.0

func _entrer() -> void:
	var p: Dictionary = plans[i]
	_faits.clear()
	for a: Node3D in acteurs:
		if is_instance_valid(a):
			a.queue_free()
	acteurs.clear()
	for a: Dictionary in p.get("acteurs", []):
		_acteur(a)
	if p.has("heure") and monde.has_method("heure"):
		monde.call("heure", p["heure"])
	if p.has("pluie") and monde.has_method("pluie"):
		monde.call("pluie", p["pluie"], true)
	_lampe.visible = p.has("lampe")
	_lampe.light_energy = float(p.get("lampe", 0.0))
	_flou(float(p.get("flou", 0.0)), float(p.get("net", 0.0)))

func _acteur(a: Dictionary) -> void:
	if not ResourceLoader.exists(Infecte) or DisplayServer.get_name() == "headless" and not a.has("toujours"):
		return
	var n := (load(Infecte) as PackedScene).instantiate() as Node3D
	n.set("modele", a.get("modele", "Rodeur"))
	n.set("graine", a.get("graine", 7 + acteurs.size()))
	n.set("monde", monde)
	n.set("vue_distance", 0.0)
	n.set("ia", a.has("vers"))
	var p := point(a["de"])
	n.position = p
	var v: Vector3 = point(a["vers"] if a.has("vers") else a.get("face", a["de"])) - p
	if v.length() > 0.1:
		n.rotation.y = atan2(-v.x, -v.z)
	add_child(n)
	if a.has("vers") and n.has_method("viser"):
		n.call("viser", point(a["vers"]), a.get("presse", false))
	acteurs.append(n)

## Ajoute un figurant au plan en cours.
func montrer(a: Dictionary) -> void:
	_acteur(a)

func _flou(loin: float, pres: float) -> void:
	var w: Variant = monde.get("monde_env")
	if not w is WorldEnvironment or not (w as WorldEnvironment).camera_attributes is CameraAttributesPractical:
		return
	var a: CameraAttributesPractical = (w as WorldEnvironment).camera_attributes
	a.dof_blur_far_enabled = loin > 0.0
	a.dof_blur_far_distance = maxf(loin, 0.1)
	a.dof_blur_far_transition = maxf(loin * 0.8, 1.0)
	a.dof_blur_near_enabled = pres > 0.0
	a.dof_blur_near_distance = maxf(pres, 0.05)
	a.dof_blur_near_transition = maxf(pres * 0.6, 0.1)
	a.dof_blur_amount = 0.07

func _image() -> void:
	var p: Dictionary = plans[i]
	var d := float(p["duree"])
	var u := clampf(t / d, 0.0, 1.0)
	var k := lerpf(u, smoothstep(0.0, 1.0, u), 0.6)
	var de := point(p["de"])
	var o := de.lerp(point(p["a"]) if p.has("a") else de, k)
	o.y = maxf(o.y, _sol(o.x, o.z) + float(p.get("sol", 0.6)))
	var vise := point(p["vise"])
	var c := vise.lerp(point(p["vise_a"]) if p.has("vise_a") else vise, k)
	# légère respiration de la caméra, comme tenue à la main
	var tr := float(p.get("tremble", 0.018))
	o += Vector3(sin(t * 0.9), sin(t * 1.3 + 1.0), sin(t * 0.7 + 2.0)) * tr
	cam.look_at_from_position(o, c + Vector3(sin(t * 0.63), sin(t * 0.81 + 2.0), 0.0) * tr * 1.5)
	var f: Array = p.get("focale", [42.0, 42.0])
	cam.fov = lerpf(f[0], f[f.size() - 1], k)
	var dit := ""
	var al := 0.0
	for x: Array in p.get("textes", []):
		if t >= float(x[0]) and t < float(x[1]):
			dit = x[2]
			al = clampf(minf(t - float(x[0]), float(x[1]) - t) * 2.5, 0.0, 1.0)
	_texte.text = dit
	_texte.modulate.a = al
	var entre := 1.0 if p.get("coupe", false) else clampf(t / 0.9, 0.0, 1.0)
	var coupe_apres: bool = i + 1 < plans.size() and plans[i + 1].get("coupe", false)
	_noir.color.a = 1.0 - minf(entre, 1.0 if coupe_apres else clampf((d - t) / 0.7, 0.0, 1.0))

func _process(delta: float) -> void:
	if fini or plans.is_empty():
		return
	_bande = move_toward(_bande, 1.0, delta * 1.6)
	var h := 0.115 * smoothstep(0.0, 1.0, _bande)
	_bandes[0].anchor_bottom = h
	_bandes[1].anchor_top = 1.0 - h
	_appui(delta)
	if fini:
		return
	t += delta
	_declencher()
	if t >= float(plans[i]["duree"]):
		t = 0.0
		if i + 1 >= plans.size():
			_finir()
			return
		i += 1
		_entrer()
	_image()

func _declencher() -> void:
	var p: Dictionary = plans[i]
	for x: Array in p.get("evts", []):
		if t >= float(x[0]) and not _faits.has(x):
			_faits[x] = true
			evenement.emit(str(x[1]))
	for x: Array in p.get("sons", []):
		if t >= float(x[0]) and not _faits.has(x):
			_faits[x] = true
			_son(x[1], x[2] if x.size() > 2 else 0.0)

	for x: Array in p.get("textes", []):
		if t >= float(x[0]) and not _faits.has(x):
			_faits[x] = true
			Voix.dire(x[2])

func _son(chemin: String, db: float) -> void:
	var f: AudioStream = null
	if chemin == "souffle":
		f = RadioCamp.souffle()
	elif ResourceLoader.exists(chemin):
		f = load(chemin)
	if f == null:
		return
	var s := AudioStreamPlayer.new()
	s.stream = f
	s.volume_db = db
	add_child(s)
	s.play()
	_sons.append(s)

## Un bouton tenu 0,8 s passe le film. Le bouton déjà enfoncé au début ne compte pas.
func _appui(delta: float) -> void:
	var bas := Input.is_action_pressed("sauter") or Input.is_action_pressed("pause") or Input.is_physical_key_pressed(KEY_ENTER)
	if not _arme:
		_arme = not bas
		return
	_tenu = minf(_tenu + delta, APPUI) if bas else maxf(0.0, _tenu - delta * 3.0)
	_montre = 2.5 if bas else maxf(0.0, _montre - delta)
	_passer.modulate.a = move_toward(_passer.modulate.a, 1.0 if _montre > 0.0 else 0.0, delta * 5.0)
	_passer.queue_redraw()
	if _tenu >= APPUI:
		passer()

func _input(e: InputEvent) -> void:
	EntreesJoueur.noter(e)
	if e.is_pressed() and not e is InputEventMouseMotion and (e is InputEventKey or e is InputEventJoypadButton):
		_montre = maxf(_montre, 2.5)

## Aucun évènement de la scène n'est perdu quand on passe.
func passer() -> void:
	if fini:
		return
	passee = true
	Voix.taire()
	while i < plans.size():
		t = 1e6
		for x: Array in plans[i].get("evts", []):
			if not _faits.has(x):
				_faits[x] = true
				evenement.emit(str(x[1]))
		i += 1
		_faits.clear()
	i = plans.size() - 1
	_finir()

func _finir() -> void:
	if fini:
		return
	fini = true
	for a: Node3D in acteurs:
		if is_instance_valid(a):
			a.queue_free()
	acteurs.clear()
	_degeler()
	_flou(0.0, 0.0)
	if not _avant.is_empty() and plans.any(func(p: Dictionary) -> bool: return p.has("heure") or p.has("pluie")):
		monde.call("heure", _avant["h"])
		monde.call("pluie", _avant["p"], true)
		monde.set("_h_cible", _avant["hc"])
		monde.set("_h_vit", _avant["hv"])
		monde.call("pluie", _avant["pc"])
	cam.current = false
	_texte.text = ""
	_passer.visible = false
	_noir.color.a = 1.0
	finie.emit()
	# le noir s'efface sur la vue du jeu, la musique s'éloigne
	var f := create_tween().set_parallel()
	f.tween_property(_noir, "color:a", 0.0, 0.9)
	for b in _bandes:
		f.tween_property(b, "modulate:a", 0.0, 0.9)
	if _musique:
		f.tween_property(_musique, "volume_db", -50.0, 5.0)
	for s in _sons:
		f.tween_property(s, "volume_db", -50.0, 1.5)
	f.chain().tween_callback(queue_free)
