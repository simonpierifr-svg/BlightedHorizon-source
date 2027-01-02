class_name LectureFeuille
extends CanvasLayer
## Une feuille lue en grand. Le jeu est en pause pendant la lecture.

signal fermee
var _joueur: Node3D
var _t: float = 0.0
var _part: bool = false
var _racine: Control
var _touche: Control
var _voix: AudioStreamPlayer

func ouvrir(titre: String, texte: String, j: Node3D) -> void:
	_joueur = j
	layer = 70
	process_mode = Node.PROCESS_MODE_ALWAYS
	j.set("actif", false)
	get_tree().paused = true
	_racine = Control.new()
	_racine.set_anchors_preset(Control.PRESET_FULL_RECT)
	_racine.modulate.a = 0.0
	add_child(_racine)
	var fond := ColorRect.new()
	fond.color = Color(0, 0, 0, 0.62)
	fond.set_anchors_preset(Control.PRESET_FULL_RECT)
	_racine.add_child(fond)
	var k := maxf(0.4, get_viewport().get_visible_rect().size.y / 1080.0)
	var feuille := Control.new()
	feuille.set_anchors_preset(Control.PRESET_CENTER)
	feuille.scale = Vector2.ONE * k
	_racine.add_child(feuille)
	var t := Label.new()
	t.text = texte
	t.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	t.add_theme_font_size_override("font_size", 25)
	t.add_theme_constant_override("line_spacing", 7)
	t.add_theme_color_override("font_color", Color(0.13, 0.12, 0.15))
	t.size.x = 620
	t.position = Vector2(-310, 0)
	var lignes := ThemeDB.fallback_font.get_multiline_string_size(texte, HORIZONTAL_ALIGNMENT_LEFT, 620, 25)
	var h := maxf(520.0, lignes.y * 1.22 + 220.0)
	var papier := Panel.new()
	var s := StyleBoxTexture.new()
	s.texture = _papier()
	papier.add_theme_stylebox_override("panel", s)
	papier.size = Vector2(760, h)
	papier.position = Vector2(-380, -h * 0.5)
	feuille.add_child(papier)
	feuille.rotation = -0.012
	var q := Label.new()
	q.text = titre
	q.add_theme_font_size_override("font_size", 30)
	q.add_theme_color_override("font_color", Color(0.30, 0.10, 0.07))
	q.position = Vector2(-310, -h * 0.5 + 62)
	feuille.add_child(q)
	t.position.y = -h * 0.5 + 126
	feuille.add_child(t)
	_touche = Control.new()
	_touche.position = Vector2(0, h * 0.5 + 44)
	_touche.draw.connect(func() -> void:
		Touches.dessiner(_touche, Vector2(-58, 0), "interagir", 1.0)
		_touche.draw_string(ThemeDB.fallback_font, Vector2(-26, 8), "Reposer", HORIZONTAL_ALIGNMENT_LEFT, -1, 22, Color(0.90, 0.89, 0.85)))
	feuille.add_child(_touche)
	var b := AudioStreamPlayer.new()
	b.stream = load("res://sons/ui/Pickup.ogg")
	b.volume_db = -12.0
	b.pitch_scale = 0.8
	add_child(b)
	b.play()
	# la personne qui a écrit la feuille la lit, jusqu'à ce qu'on la repose
	_voix = Voix.lecteur()
	_voix.stream = Voix.flux(texte)
	add_child(_voix)
	if _voix.stream:
		create_tween().tween_callback(_voix.play).set_delay(0.5)

## Papier jauni, plus sombre au bord.
static func _papier() -> ImageTexture:
	var n := FastNoiseLite.new()
	n.seed = 5
	n.frequency = 0.02
	n.fractal_octaves = 5
	var i := Image.create(190, 190, false, Image.FORMAT_RGB8)
	for y in 190:
		for x in 190:
			var bord := minf(minf(x, 189 - x), minf(y, 189 - y)) / 30.0
			var v := 0.92 + 0.10 * n.get_noise_2d(x, y) + 0.03 * n.get_noise_2d(x * 9.0, y * 9.0) - 0.16 * pow(1.0 - clampf(bord, 0.0, 1.0), 2.0)
			i.set_pixel(x, y, Color(0.80 * v, 0.74 * v, 0.61 * v))
	return ImageTexture.create_from_image(i)

func _input(e: InputEvent) -> void:
	EntreesJoueur.noter(e)

func _process(d: float) -> void:
	_t += d
	_racine.modulate.a = move_toward(_racine.modulate.a, 0.0 if _part else 1.0, d * 5.0)
	_touche.queue_redraw()
	if _part:
		_voix.volume_db -= d * 120.0
		if _racine.modulate.a <= 0.0 and not _appui():
			get_tree().paused = false
			_joueur.set("actif", true)
			fermee.emit()
			queue_free()
	elif _t > 0.5 and (Input.is_action_just_pressed("interagir") or Input.is_action_just_pressed("sauter") or Input.is_action_just_pressed("accroupir") or Input.is_action_just_pressed("pause") or Input.is_physical_key_pressed(KEY_ENTER)):
		_part = true

func _appui() -> bool:
	return Input.is_action_pressed("interagir") or Input.is_action_pressed("sauter") or Input.is_action_pressed("accroupir") or Input.is_action_pressed("pause")

func fermer() -> void:
	_part = true
