class_name EcranTitre
extends Node3D
## Écran titre posé sur la vraie île : caméra lente au ponton, Jouer / Réglages / Quitter, à la manette ou à la souris.

## reprise : continuer la partie enregistrée
signal jouer(reprise: bool)
var monde: Node3D
var joueur: Node3D
var _cam: Camera3D
var _calque: CanvasLayer
var _t: float = 0.0
var _ponton: Vector3
var _vers: Vector3
var _boutons: Array[Button] = []
var _musique: AudioStreamPlayer
var _parti: bool = false
var _reglages: bool = false

func lancer(m: Node3D, j: Node3D) -> void:
	monde = m
	joueur = j
	EntreesJoueur.installer()
	_ponton = (monde.call("lieu", "ponton") as Transform3D).origin
	_vers = ((monde.call("lieu", "camp") as Transform3D).origin - _ponton)
	_vers.y = 0.0
	_vers = _vers.normalized()
	_cam = Camera3D.new()
	_cam.fov = 48.0
	_cam.far = 1500.0
	add_child(_cam)
	_cam.make_current()
	_cadrer()
	_calque = CanvasLayer.new()
	_calque.layer = 5
	add_child(_calque)
	var ombre := TextureRect.new()
	var g := Gradient.new()
	g.set_color(0, Color(0.01, 0.012, 0.012, 0.82))
	g.set_color(1, Color(0.01, 0.012, 0.012, 0.0))
	var gt := GradientTexture2D.new()
	gt.gradient = g
	ombre.texture = gt
	ombre.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	ombre.set_anchors_preset(Control.PRESET_FULL_RECT)
	ombre.anchor_right = 0.62
	_calque.add_child(ombre)
	var v := VBoxContainer.new()
	v.add_theme_constant_override("separation", 6)
	v.set_anchors_preset(Control.PRESET_CENTER_LEFT)
	v.grow_vertical = Control.GROW_DIRECTION_BOTH
	v.offset_left = 150.0
	_calque.add_child(v)
	_ligne(v, "BLIGHTED HORIZON", 68, Color(0.90, 0.87, 0.80))
	_ligne(v, "Dernier signal", 27, Color(0.74, 0.62, 0.40))
	var e := Control.new()
	e.custom_minimum_size = Vector2(0, 44)
	v.add_child(e)
	if Sauvegarde.existe():
		_bouton(v, "Continuer", _partir.bind(true))
		_bouton(v, "Nouvelle partie", _partir.bind(false))
	else:
		_bouton(v, "Jouer", _partir.bind(false))
	_bouton(v, "Réglages", _ouvrir_reglages)
	_bouton(v, "Quitter", func() -> void: get_tree().quit())
	for i in _boutons.size():
		_boutons[i].focus_neighbor_top = _boutons[i].get_path_to(_boutons[wrapi(i - 1, 0, _boutons.size())])
		_boutons[i].focus_neighbor_bottom = _boutons[i].get_path_to(_boutons[wrapi(i + 1, 0, _boutons.size())])
	_musique = AudioStreamPlayer.new()
	_musique.stream = load("res://sons/histoire/theme_fin.ogg")
	_musique.volume_db = -14.0
	add_child(_musique)
	_musique.play()
	Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
	_boutons[0].grab_focus()

func _ligne(p: Node, texte: String, taille: int, c: Color) -> void:
	var l := Label.new()
	l.text = texte
	l.add_theme_font_size_override("font_size", taille)
	l.add_theme_color_override("font_color", c)
	p.add_child(l)

func _style(actif: bool) -> StyleBoxFlat:
	var s := StyleBoxFlat.new()
	s.bg_color = Color(1, 1, 1, 0.085 if actif else 0.0)
	s.border_color = Color(0.74, 0.62, 0.40)
	s.border_width_left = 3 if actif else 0
	s.content_margin_left = 22.0
	s.content_margin_top = 11.0
	s.content_margin_bottom = 11.0
	return s

func _bouton(p: Node, texte: String, f: Callable) -> void:
	var b := Button.new()
	b.text = texte
	b.alignment = HORIZONTAL_ALIGNMENT_LEFT
	b.custom_minimum_size = Vector2(420, 56)
	b.add_theme_font_size_override("font_size", 26)
	for n: String in ["normal", "hover", "pressed", "focus"]:
		b.add_theme_stylebox_override(n, _style(n in ["focus", "pressed"]))
	b.add_theme_color_override("font_color", Color(0.72, 0.70, 0.65))
	for n: String in ["font_focus_color", "font_hover_color", "font_pressed_color"]:
		b.add_theme_color_override(n, Color(0.95, 0.93, 0.87))
	b.mouse_entered.connect(b.grab_focus)
	b.pressed.connect(f)
	p.add_child(b)
	_boutons.append(b)

func _cadrer() -> void:
	# sur l'eau, au ras du ponton, face à la forêt ; dérive lente
	var cote := _vers.cross(Vector3.UP).normalized()
	var o := _ponton - _vers * 24.0 + cote * (5.0 + sin(_t * 0.045) * 5.0)
	o.y = maxf(maxf(float(monde.call("hauteur", o.x, o.z)), 0.0) + 1.0, 1.7 + sin(_t * 0.5) * 0.05)
	_cam.look_at_from_position(o, _ponton + _vers * 25.0 + cote * 9.0 + Vector3.UP * 5.0)

func _process(delta: float) -> void:
	if _parti or _cam == null:
		return
	_t += delta
	_cadrer()
	if _reglages and not (joueur.get("interface") as Object).call("pause_ouverte"):
		_reglages = false
		_calque.visible = true
		Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
		_boutons[_boutons.size() - 2].grab_focus()

func _ouvrir_reglages() -> void:
	var i: Variant = joueur.get("interface") if joueur else null
	if i is Object and (i as Object).has_method("ouvrir_pause"):
		(i as Object).call("ouvrir_pause")
		_reglages = true
		_calque.visible = false

func _partir(reprise: bool = false) -> void:
	if _parti:
		return
	_parti = true
	var noir := ColorRect.new()
	noir.color = Color(0, 0, 0, 0)
	noir.set_anchors_preset(Control.PRESET_FULL_RECT)
	_calque.add_child(noir)
	var f := create_tween().set_parallel()
	f.tween_property(noir, "color:a", 1.0, 0.9)
	f.tween_property(_musique, "volume_db", -50.0, 0.9)
	await f.finished
	_cam.current = false
	jouer.emit(reprise)
	queue_free()
