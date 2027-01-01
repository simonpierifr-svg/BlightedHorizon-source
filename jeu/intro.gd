class_name IntroFilmee
extends Node3D
## Trois plans filmés sur les lieux de la mission, avec textes. Croix, Options, Espace ou Échap pour passer.

signal finie
const DUREES: Array = [6.5, 6.0, 6.5]
const TEXTES: Array = ["Île de Vauclair. Jour 41.", "La Garde a coulé les bateaux. Personne ne devait repartir.", "Mais au camp, il reste une radio."]
var monde: Node3D
var _cam: Camera3D
var _plans: Array = []
var _i: int = 0
var _t: float = 0.0
var _texte: Label
var _calque: CanvasLayer
var _noir: ColorRect
var _fini: bool = false
var _musique: AudioStreamPlayer

func lancer(m: Node3D) -> void:
	monde = m
	_cam = Camera3D.new()
	_cam.fov = 42.0
	_cam.far = 1500.0
	add_child(_cam)
	var ponton := (monde.call("lieu", "ponton") as Transform3D).origin
	var route := (monde.call("lieu", "route") as Transform3D).origin
	var camp := (monde.call("lieu", "camp") as Transform3D).origin
	# approche du feu de camp, par le chemin et au-dessus des sacs
	var sol := func(x: float, z: float, h: float) -> Vector3:
		return Vector3(x, float(monde.call("hauteur", x, z)) + h if monde.has_method("hauteur") else h, z)
	# chaque plan : départ, arrivée, cible de départ, cible d'arrivée
	var vers := (camp - ponton).normalized()
	var cote := vers.cross(Vector3.UP).normalized()
	_plans = [
		[ponton - vers * 34.0 + Vector3.UP * 2.2, ponton - vers * 16.0 + Vector3.UP * 5.0 + cote * 6.0, ponton + Vector3.UP * 3.0, ponton + vers * 40.0 + Vector3.UP * 7.0],
		[route + Vector3(7.5, 1.1, 5.5), route + Vector3(5.0, 1.5, 8.0), route + Vector3.UP * 0.9, route + Vector3.UP * 1.1],
[sol.call(28.5, 75.4, 1.5), sol.call(34.5, 79.9, 2.2), sol.call(48.0, 90.0, 1.6), sol.call(48.0, 90.0, 1.5)]]
	_calque = CanvasLayer.new()
	_calque.layer = 80
	for haut: bool in [true, false]:
		var b := ColorRect.new()
		b.color = Color.BLACK
		b.set_anchors_preset(Control.PRESET_TOP_WIDE if haut else Control.PRESET_BOTTOM_WIDE)
		b.anchor_bottom = 0.115 if haut else 1.0
		b.anchor_top = 0.0 if haut else 0.885
		_calque.add_child(b)
	_texte = Label.new()
	_texte.set_anchors_preset(Control.PRESET_FULL_RECT)
	_texte.anchor_top = 0.885
	_texte.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	_texte.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	_texte.add_theme_font_size_override("font_size", 28)
	_texte.add_theme_color_override("font_color", Color(0.84, 0.81, 0.74))
	_calque.add_child(_texte)
	_noir = ColorRect.new()
	_noir.color = Color.BLACK
	_noir.set_anchors_preset(Control.PRESET_FULL_RECT)
	_noir.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_calque.add_child(_noir)
	add_child(_calque)
	_cam.make_current()
	_musique = AudioStreamPlayer.new()
	_musique.stream = load("res://sons/histoire/theme_ouverture.ogg")
	_musique.volume_db = -6.0
	add_child(_musique)
	_musique.play()
	_image()

func _image() -> void:
	var p: Array = _plans[_i]
	var d := float(DUREES[_i])
	var k := smoothstep(0.0, 1.0, _t / d) * 0.5 + _t / d * 0.5
	var o: Vector3 = (p[0] as Vector3).lerp(p[1], k)
	if monde.has_method("hauteur"):
		o.y = maxf(o.y, maxf(float(monde.call("hauteur", o.x, o.z)), 0.0) + 1.0)
	o += Vector3(sin(_t * 0.9), sin(_t * 1.3 + 1.0), 0) * 0.025
	_cam.look_at_from_position(o, (p[2] as Vector3).lerp(p[3], k))
	_texte.text = TEXTES[_i]
	_texte.modulate.a = clampf(minf(_t - 0.8, d - 0.6 - _t), 0.0, 1.0)
	_noir.color.a = 1.0 - clampf(minf(_t / 1.0, (d - _t) / 0.7), 0.0, 1.0)

func _process(delta: float) -> void:
	if _fini or _plans.is_empty():
		return
	_t += delta
	if _t >= float(DUREES[_i]):
		_t = 0.0
		_i += 1
		if _i >= _plans.size():
			_finir()
			return
	_image()

func _unhandled_input(e: InputEvent) -> void:
	if e.is_pressed() and not e.is_echo() and (e is InputEventKey and (e as InputEventKey).physical_keycode in [KEY_SPACE, KEY_ESCAPE, KEY_ENTER] or e is InputEventJoypadButton and (e as InputEventJoypadButton).button_index in [JOY_BUTTON_A, JOY_BUTTON_START]):
		get_viewport().set_input_as_handled()
		_finir()

func _finir() -> void:
	if _fini:
		return
	_fini = true
	_cam.current = false
	_calque.queue_free()
	finie.emit()
	var f := create_tween()
	f.tween_property(_musique, "volume_db", -50.0, 5.0)
	f.tween_callback(queue_free)
