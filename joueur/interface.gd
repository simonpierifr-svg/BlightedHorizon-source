class_name InterfaceJoueur
extends CanvasLayer
## Affichage sobre : réticule, munitions, santé, messages, blessures, et menu pause utilisable à la manette.

const InventaireJoueur := preload("res://joueur/inventaire.gd")
const CLAIR := Color(0.90, 0.89, 0.85)
const DOUX := Color(0.90, 0.89, 0.85, 0.55)
const ROUGE := Color(0.62, 0.07, 0.05)
const RENDUS := [["Natif", 1.0], ["FSR qualité", 0.67], ["FSR équilibré", 0.59], ["FSR performance", 0.5]]
const QUALITES := ["Basse", "Moyenne", "Haute", "Ultra"]

var joueur: Joueur
var rendu := 0
var qualite := 2
var plein_ecran := true
var auto_qualite := true        ## lu par jeu/ ; choisir une qualité à la main le met sur Non
var volumes := {"son": 1.0, "musique": 1.0, "voix": 1.0}
var sac: InventaireJoueur

var _racine: Control
var _reticule: Control
var _voile: Control
var _bas_gauche: Control
var _munitions: Label
var _reserve: Label
var _titre: Label
var _t_ombre: GradientTexture2D
var _fond_arme: Control
var _reperes: Control
var _arme_bloc: Control
var _msg: Label
var _obj: Label
var _action: HBoxContainer
var _action_txt: Label
var _touche: Control
var _noir: ColorRect
var _fin: Label
var _pause: Control
var _titre_menu: Label
var _lignes: Array[Control] = []
var _gras: FontVariation
var _fine: FontVariation
var _blessures: Array[Dictionary] = []
var _t_msg := 0.0
var _t_vie := 4.0
var _t_objet := 3.0
var _t_touche := 0.0
var _ecart := 10.0
var _alpha_ret := 1.0
var _t_soin := 0.0
var _mort := false
var _t_fin := 0.0
var _mode_avant := Input.MOUSE_MODE_CAPTURED
var _t_blessure: Texture2D
var _t_vignette: Texture2D

func _ready() -> void:
	layer = 5; process_mode = Node.PROCESS_MODE_ALWAYS
	_t_blessure = load("res://joueur/textures/blessure.png"); _t_vignette = load("res://joueur/textures/vignette.png")
	_fine = FontVariation.new(); _fine.base_font = ThemeDB.fallback_font; _fine.spacing_glyph = 1
	_gras = FontVariation.new(); _gras.base_font = ThemeDB.fallback_font; _gras.variation_embolden = 0.55; _gras.spacing_glyph = 1
	_racine = Control.new(); _racine.mouse_filter = Control.MOUSE_FILTER_IGNORE; add_child(_racine)
	_voile = _dessin(_dessine_voile)
	_reticule = _dessin(_dessine_reticule); _reticule.set_anchors_preset(Control.PRESET_CENTER)
	_bas_gauche = _dessin(_dessine_vie); _bas_gauche.set_anchors_preset(Control.PRESET_BOTTOM_LEFT)
	_arme_bloc = Control.new(); _arme_bloc.mouse_filter = Control.MOUSE_FILTER_IGNORE; _arme_bloc.set_anchors_preset(Control.PRESET_BOTTOM_RIGHT); _racine.add_child(_arme_bloc)
	_fond_arme = Control.new(); var fond := _fond_arme; fond.mouse_filter = Control.MOUSE_FILTER_IGNORE; fond.draw.connect(func() -> void: _ombre(fond, Rect2(-430, -200, 480, 210), 0.50)); _arme_bloc.add_child(fond)
	_munitions = _texte(_arme_bloc, 46, CLAIR, _gras, HORIZONTAL_ALIGNMENT_RIGHT, Rect2(-260, -122, 130, 60)); _reserve = _texte(_arme_bloc, 22, Color(CLAIR, 0.88), _fine, HORIZONTAL_ALIGNMENT_LEFT, Rect2(-120, -98, 80, 32)); _titre = _texte(_arme_bloc, 18, CLAIR, _fine, HORIZONTAL_ALIGNMENT_RIGHT, Rect2(-360, -142, 310, 26))
	_reperes = _dessin(_dessine_reperes); _racine.remove_child(_reperes); _arme_bloc.add_child(_reperes)
	_obj = _texte(_racine, 19, Color(CLAIR, 0.78), _fine, HORIZONTAL_ALIGNMENT_LEFT, Rect2(56, 44, 640, 90)); _obj.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	_msg = _texte(_racine, 24, CLAIR, _fine, HORIZONTAL_ALIGNMENT_CENTER, Rect2(-520, -178, 1040, 80)); _msg.set_anchors_preset(Control.PRESET_CENTER_BOTTOM); _msg.position = Vector2(-520, -178); _msg.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART; _msg.vertical_alignment = VERTICAL_ALIGNMENT_BOTTOM
	_action = HBoxContainer.new(); _action.mouse_filter = Control.MOUSE_FILTER_IGNORE; _action.add_theme_constant_override("separation", 12); _racine.add_child(_action)
	_touche = Control.new(); _touche.custom_minimum_size = Vector2(32, 32); _touche.draw.connect(_dessine_touche); _action.add_child(_touche); _action_txt = _texte(_action, 21, CLAIR, _fine, HORIZONTAL_ALIGNMENT_LEFT, Rect2()); _action.visible = false
	_noir = ColorRect.new(); _noir.color = Color(0, 0, 0, 0); _noir.mouse_filter = Control.MOUSE_FILTER_IGNORE; _racine.add_child(_noir)
	_fin = _texte(_racine, 44, CLAIR, _fine, HORIZONTAL_ALIGNMENT_CENTER, Rect2(0, 0, 900, 70)); _fin.text = "Vous êtes mort"; _fin.modulate.a = 0.0
	sac = InventaireJoueur.new(); sac.joueur = joueur; sac.fine = _fine; sac.gras = _gras; _racine.add_child(sac); _racine.move_child(sac, _msg.get_index())
	AudioServer.bus_layout_changed.connect(appliquer_volumes); AudioServer.bus_renamed.connect(func(_i: int, _a: StringName, _b: StringName) -> void: appliquer_volumes())
	_monter_pause(); get_viewport().size_changed.connect(_ajuster); _ajuster(); munitions_changees()

func _dessin(f: Callable) -> Control:
	var c := Control.new(); c.mouse_filter = Control.MOUSE_FILTER_IGNORE; c.draw.connect(f); _racine.add_child(c); return c

func _texte(p: Node, t: int, c: Color, f: Font, al: HorizontalAlignment, r: Rect2) -> Label:
	var l := Label.new(); l.add_theme_font_override("font", f); l.add_theme_font_size_override("font_size", t); l.add_theme_color_override("font_color", c); l.add_theme_color_override("font_shadow_color", Color(0, 0, 0, 0.65)); l.add_theme_constant_override("shadow_offset_x", 1); l.add_theme_constant_override("shadow_offset_y", 1); l.add_theme_constant_override("shadow_outline_size", 4)
	l.horizontal_alignment = al; l.mouse_filter = Control.MOUSE_FILTER_IGNORE; p.add_child(l); l.position = r.position; l.size = r.size; return l

func _ajuster() -> void:
	var v := get_viewport().get_visible_rect().size; var k := maxf(0.35, v.y / 1080.0); _racine.scale = Vector2.ONE * k; _racine.size = v / k
	for c: Control in [_noir, _voile, sac]: c.position = Vector2.ZERO; c.size = _racine.size
	_fin.position = _racine.size * 0.5 - Vector2(450, 35); if _pause: _pause.position = Vector2.ZERO; _pause.size = _racine.size

# ---------------------------------------------------------------- appels du joueur

func munitions_changees() -> void:
	if joueur == null or joueur.vue == null: return
	var i := joueur.objet; var f := joueur.vue.fiches[i]; _munitions.text = str(joueur.munitions[i]) if i < 3 else ""; _reserve.text = "/ %d" % joueur.reserves[i] if i < 3 else ""; _titre.text = f.titre
	_munitions.add_theme_color_override("font_color", Color(0.85, 0.34, 0.24) if i < 3 and joueur.munitions[i] <= int(f.chargeur) / 5 else CLAIR); _t_objet = maxf(_t_objet, 2.5)

func objet_change() -> void: _t_objet = 3.0; munitions_changees(); _reperes.queue_redraw()
func touche() -> void: _t_touche = 0.16
func soin() -> void: _t_vie = 4.0; _t_soin = 0.7
func message(t: String, duree := 3.0) -> void: _msg.text = t; _t_msg = duree
func objectif(t: String) -> void: _obj.text = t

func action(t: String) -> void:
	_action.visible = t != "" and not _mort
	if t == "" : return
	if _action_txt.text != t: _action_txt.text = t
	_touche.queue_redraw(); _action.reset_size(); _action.position = Vector2(_racine.size.x * 0.5 - _action.size.x * 0.5, _racine.size.y * 0.60)

## angle : 0 = de face, positif vers la droite
func blessure(angle: float, degats: float) -> void:
	if _blessures.size() > 4: _blessures.pop_front()
	_blessures.append({"a": angle, "t": 1.0, "f": clampf(degats / 28.0, 0.35, 1.0)}); _t_vie = 5.0

func mort_affichee(v: bool) -> void:
	_mort = v; _t_fin = 0.0
	if not v: _blessures.clear()

# ---------------------------------------------------------------- dessin

func _process(dt: float) -> void:
	if not visible and not _pause.visible: return
	if sac.ouvert and Input.is_action_just_pressed("pause"): sac.fermer(); joueur.sac_ferme(); return
	if Input.is_action_just_pressed("pause") and (joueur.actif or _pause.visible):
		if _pause.visible: fermer_pause()
		elif joueur.vivant: ouvrir_pause(); return
	elif _pause.visible and Input.is_action_just_pressed("ui_cancel"): fermer_pause()
	if get_tree().paused: return
	var j := joueur; _t_msg -= dt; _msg.modulate.a = move_toward(_msg.modulate.a, 1.0 if _t_msg > 0.0 else 0.0, dt * 3.5)
	var agit := j.sante < 60.0 or j.endurance < 99.0
	_t_vie = maxf(_t_vie - dt, 1.0 if agit else 0.0); _bas_gauche.modulate.a = move_toward(_bas_gauche.modulate.a, 1.0 if _t_vie > 0.0 else 0.72, dt * 1.8); _bas_gauche.queue_redraw(); _t_soin -= dt
	_t_objet -= dt; _titre.modulate.a = move_toward(_titre.modulate.a, 1.0 if _t_objet > 0.0 else 0.0, dt * 2.5); _reperes.modulate.a = _titre.modulate.a; _fond_arme.modulate.a = 1.0 if joueur.objet < 3 else _titre.modulate.a
	for c: Control in [_bas_gauche, _arme_bloc, _reticule, _obj]: c.visible = not _mort
	var f := j.vue.fiche(); var bouge := Vector2(j.velocity.x, j.velocity.z).length() / 5.5
	var but := 7.0 + float(f.dispersion) * 6.5 * (1.0 + bouge * 0.9) + j._chaleur * 6.0; _ecart = lerpf(_ecart, but, 1.0 - exp(-dt * 16.0))
	var cache := j.visee > 0.25 or j.en_course or (j.vue.occupee() and not j.vue.pret_a_lancer()) or j.en_nage; _alpha_ret = move_toward(_alpha_ret, 0.0 if cache else 1.0, dt * 7.0); _t_touche -= dt; _reticule.queue_redraw()
	for b in _blessures: b.t -= dt * 0.85
	_blessures = _blessures.filter(func(b: Dictionary) -> bool: return b.t > 0.0); _voile.queue_redraw()
	if _mort:
		_t_fin += dt; _noir.color.a = smoothstep(1.0, 2.6, _t_fin) * 0.93; _fin.modulate.a = smoothstep(1.6, 2.8, _t_fin) * 0.85
	elif _noir.color.a > 0.0: _noir.color.a = maxf(0.0, _noir.color.a - dt * 1.1); _fin.modulate.a = 0.0

func _dessine_reticule() -> void:
	var a := _alpha_ret * 0.72
	if a > 0.01:
		if joueur.objet == 3 or joueur.vue.mode != "": _reticule.draw_circle(Vector2.ZERO, 1.7, Color(CLAIR, a * 0.7))
		else:
			_reticule.draw_circle(Vector2.ZERO, 1.5, Color(0, 0, 0, a * 0.6)); _reticule.draw_circle(Vector2.ZERO, 1.1, Color(CLAIR, a))
			for d: Vector2 in [Vector2.UP, Vector2.DOWN, Vector2.LEFT, Vector2.RIGHT]: _reticule.draw_line(d * (_ecart - 1), d * (_ecart + 8), Color(0, 0, 0, a * 0.45), 3.2); _reticule.draw_line(d * _ecart, d * (_ecart + 7), Color(CLAIR, a), 1.5)
	if _t_touche > 0.0:
		var c := Color(CLAIR, _t_touche / 0.16 * 0.85)
		for d: Vector2 in [Vector2(1, 1), Vector2(-1, 1), Vector2(1, -1), Vector2(-1, -1)]: _reticule.draw_line(d * 7.0, d * 12.0, c, 1.6)

## Ombre très douce derrière les indications des coins : lisibles sur la neige, le ciel ou l'herbe claire.
func _ombre(c: Control, r: Rect2, a: float) -> void:
	if _t_ombre == null:
		var g := Gradient.new(); g.offsets = PackedFloat32Array([0.0, 0.35, 0.7, 1.0]); g.colors = PackedColorArray([Color(1, 1, 1, 1), Color(1, 1, 1, 0.72), Color(1, 1, 1, 0.2), Color(1, 1, 1, 0)])
		_t_ombre = GradientTexture2D.new(); _t_ombre.gradient = g; _t_ombre.fill = GradientTexture2D.FILL_RADIAL; _t_ombre.fill_from = Vector2(0.5, 0.5); _t_ombre.fill_to = Vector2(1.0, 0.5); _t_ombre.width = 128; _t_ombre.height = 128
	c.draw_texture_rect(_t_ombre, r, false, Color(0.01, 0.012, 0.014, a))

func _dessine_vie() -> void:
	_ombre(_bas_gauche, Rect2(-40, -150, 402, 150), 0.55)
	var o := Vector2(56, -78); var l := 210.0; var s := joueur.sante / 100.0; var c := CLAIR if s > 0.35 else ROUGE.lerp(Color(0.9, 0.2, 0.14), 0.5 + 0.5 * sin(Time.get_ticks_msec() * 0.006))
	if _t_soin > 0.0: c = c.lerp(Color(0.62, 0.80, 0.55), _t_soin / 0.7)
	_bas_gauche.draw_rect(Rect2(o - Vector2(1, 1), Vector2(l + 2, 7)), Color(0, 0, 0, 0.42)); _bas_gauche.draw_rect(Rect2(o, Vector2(l * s, 5)), Color(c, 0.88))
	var p := o + Vector2(0, 12); var e := joueur.endurance / 100.0
	_bas_gauche.draw_rect(Rect2(p - Vector2(1, 1), Vector2(l * 0.72 + 2, 4)), Color(0, 0, 0, 0.36)); _bas_gauche.draw_rect(Rect2(p, Vector2(l * 0.72 * e, 2)), Color(CLAIR, 0.55) if not joueur._essouffle else Color(0.80, 0.55, 0.25, 0.8))

func _dessine_reperes() -> void:
	for i in 4: _reperes.draw_rect(Rect2(-50 - (4 - i) * 26 + 6, -52, 20, 3), Color(CLAIR, 0.85 if i == joueur.objet else 0.25))

func _dessine_voile() -> void:
	var t := _voile.size; var c := t * 0.5; var k := t.length() * 0.5
	var bas := (1.0 - smoothstep(5.0, 45.0, joueur.sante)) if joueur.vivant else 1.0
	if bas > 0.0: _voile.draw_texture_rect(_t_vignette, Rect2(Vector2.ZERO, t), false, Color(0.20, 0.012, 0.008, bas * (0.60 + 0.08 * sin(Time.get_ticks_msec() * 0.005))))
	for b in _blessures:
		_voile.draw_set_transform(c, b.a, Vector2(1.0, 1.0)); _voile.draw_texture_rect(_t_blessure, Rect2(-k, -k, k * 2, k * 2), false, Color(0.38, 0.018, 0.012, smoothstep(0.0, 0.8, b.t) * b.f * 0.58))
	_voile.draw_set_transform(Vector2.ZERO)

func _dessine_touche() -> void:
	var c := Vector2(16, 16)
	if EntreesJoueur.manette_active:
		_touche.draw_circle(c, 15, Color(0, 0, 0, 0.55)); _touche.draw_arc(c, 15, 0, TAU, 40, Color(CLAIR, 0.8), 1.5, true)
		var p := PackedVector2Array([c + Vector2(0, -8), c + Vector2(7.6, 5), c + Vector2(-7.6, 5), c + Vector2(0, -8), c + Vector2(7.6, 5)]); _touche.draw_polyline(p, Color(0.52, 0.80, 0.72), 2.0, true)
	else:
		_touche.draw_rect(Rect2(2, 2, 28, 28), Color(0, 0, 0, 0.55)); _touche.draw_rect(Rect2(2, 2, 28, 28), Color(CLAIR, 0.8), false, 1.5); _touche.draw_string(_gras, Vector2(2, 23), "E", HORIZONTAL_ALIGNMENT_CENTER, 28, 19, CLAIR)

# ---------------------------------------------------------------- menu pause

func _style(c: Color, b := Color(0, 0, 0, 0)) -> StyleBoxFlat:
	var s := StyleBoxFlat.new(); s.bg_color = c; s.content_margin_left = 22; s.content_margin_right = 22; s.content_margin_top = 11; s.content_margin_bottom = 11; s.border_color = b; s.border_width_left = 3 if b.a > 0.0 else 0; return s

func _monter_pause() -> void:
	_pause = Control.new(); _pause.visible = false; _racine.add_child(_pause)
	var f := ColorRect.new(); f.color = Color(0.012, 0.014, 0.015, 0.84); f.set_anchors_preset(Control.PRESET_FULL_RECT); _pause.add_child(f)
	var v := VBoxContainer.new(); v.add_theme_constant_override("separation", 4); _pause.add_child(v); v.set_anchors_preset(Control.PRESET_CENTER_LEFT); v.position = Vector2(150, -413); v.custom_minimum_size = Vector2(640, 0)
	var t := _texte(v, 40, CLAIR, _fine, HORIZONTAL_ALIGNMENT_LEFT, Rect2()); t.text = "Pause"; _titre_menu = t
	var e := Control.new(); e.custom_minimum_size = Vector2(0, 26); v.add_child(e)
	_bouton(v, "Reprendre", fermer_pause)
	_choix(v, "Sensibilité du regard", func() -> String: return "%d %%" % roundi(joueur.sensibilite * 100), func(d: int) -> void: joueur.sensibilite = clampf(snappedf(joueur.sensibilite + d * 0.1, 0.1), 0.2, 3.0))
	_choix(v, "Inverser l'axe vertical", func() -> String: return "Oui" if joueur.inverser_y else "Non", func(_d: int) -> void: joueur.inverser_y = not joueur.inverser_y)
	_choix(v, "Vibrations", func() -> String: return "Oui" if joueur.vibrations else "Non", func(_d: int) -> void: joueur.vibrations = not joueur.vibrations)
	_choix(v, "Qualité de l'image", func() -> String: return QUALITES[qualite], func(d: int) -> void: qualite = clampi(qualite + d, 0, 3); auto_qualite = false; _relire(); _appliquer_qualite())
	_choix(v, "Qualité automatique", func() -> String: return "Oui" if auto_qualite else "Non", func(_d: int) -> void: auto_qualite = not auto_qualite)
	_choix(v, "Résolution de rendu", func() -> String: return RENDUS[rendu][0], func(d: int) -> void: rendu = wrapi(rendu + d, 0, RENDUS.size()); _appliquer_rendu())
	_choix(v, "Plein écran", func() -> String: return "Oui" if plein_ecran else "Non", func(_d: int) -> void: plein_ecran = not plein_ecran; _appliquer_ecran())
	for k: String in ["Son", "Musique", "Voix"]: _choix(v, k, func() -> String: return "%d %%" % roundi(float(volumes[k.to_lower()]) * 100.0), func(d: int) -> void: volumes[k.to_lower()] = clampf(snappedf(float(volumes[k.to_lower()]) + d * 0.1, 0.1), 0.0, 1.0); appliquer_volumes())
	_bouton(v, "Quitter le jeu", func() -> void: _enregistrer(); get_tree().quit())
	_relier()

## Chaîne la navigation entre les lignes montrées : « Son », « Musique » et « Voix » n'existent que si leur bus existe.
func _relier() -> void:
	for k: String in ["Son", "Musique", "Voix"]: ((_lignes_valeur[k] as Label).get_parent() as Control).visible = _bus(k.to_lower()) >= 0
	var l: Array = _lignes.filter(func(c: Control) -> bool: return c.visible)
	for i in l.size():
		var c: Control = l[i]; c.focus_neighbor_top = c.get_path_to(l[wrapi(i - 1, 0, l.size())]); c.focus_neighbor_bottom = c.get_path_to(l[wrapi(i + 1, 0, l.size())]); c.focus_neighbor_left = c.get_path_to(c); c.focus_neighbor_right = c.get_path_to(c)

func _bus(quoi: String) -> int: return SonsJoueur.trouve_bus(["Son", "Sons", "Bruitages", "SFX"] if quoi == "son" else ["Voix"] if quoi == "voix" else ["Musique", "Musiques", "Music"])

func appliquer_volumes() -> void:
	for k: String in volumes:
		var b := _bus(k); var v := clampf(float(volumes[k]), 0.0, 1.0)
		if b >= 0: AudioServer.set_bus_volume_db(b, linear_to_db(maxf(v * v, 0.0001))); AudioServer.set_bus_mute(b, v <= 0.001)
	if joueur and joueur.is_node_ready(): joueur.choisir_bus()

func _relire() -> void:
	for k: String in _lecteurs: (_lignes_valeur[k] as Label).text = "‹   %s   ›" % (_lecteurs[k] as Callable).call()

## Pour la qualité automatique : change le niveau sans la désactiver.
func regler_qualite(n: int) -> void: qualite = clampi(n, 0, 3); _relire(); _appliquer_qualite()

func _bouton(p: Node, texte: String, f: Callable) -> Button:
	var b := Button.new(); b.text = texte; b.alignment = HORIZONTAL_ALIGNMENT_LEFT; b.custom_minimum_size = Vector2(640, 52); b.add_theme_font_override("font", _fine); b.add_theme_font_size_override("font_size", 23)
	for e: String in ["normal", "hover", "pressed", "focus", "disabled"]: b.add_theme_stylebox_override(e, _style(Color(1, 1, 1, 0.085), Color(0.74, 0.62, 0.40)) if e in ["focus", "pressed"] else _style(Color(1, 1, 1, 0.0)))
	b.add_theme_color_override("font_color", DOUX); b.add_theme_color_override("font_focus_color", CLAIR); b.add_theme_color_override("font_hover_color", CLAIR); b.add_theme_color_override("font_pressed_color", CLAIR); b.add_theme_color_override("font_hover_pressed_color", CLAIR)
	b.mouse_entered.connect(b.grab_focus); b.pressed.connect(f); p.add_child(b); _lignes.append(b); return b

func _choix(p: Node, texte: String, lire: Callable, changer: Callable) -> void:
	var val: Label; var agir := func(d: int) -> void: changer.call(d); (_lignes_valeur[texte] as Label).text = "‹   %s   ›" % lire.call()
	var b := _bouton(p, texte, func() -> void: agir.call(1))
	val = _texte(b, 21, CLAIR, _fine, HORIZONTAL_ALIGNMENT_RIGHT, Rect2(300, 0, 318, 52)); val.vertical_alignment = VERTICAL_ALIGNMENT_CENTER; _lignes_valeur[texte] = val; _lecteurs[texte] = lire
	b.gui_input.connect(func(e: InputEvent) -> void:
		if e.is_action_pressed("ui_right", true): agir.call(1); b.accept_event()
		elif e.is_action_pressed("ui_left", true): agir.call(-1); b.accept_event())

var _lignes_valeur: Dictionary = {}
var _lecteurs: Dictionary = {}

func pause_ouverte() -> bool: return _pause.visible

## Affichage de jeu (réticule, munitions, santé, textes), sans toucher au menu.
func _montrer_jeu(v: bool) -> void:
	for c: Control in [_voile, _reticule, _bas_gauche, _arme_bloc, _obj, _msg, _noir, _fin]: c.visible = v
	if not v: _action.visible = false

func ouvrir_pause() -> void:
	if _pause.visible: return
	sac.fermer(); _relire(); _relier(); visible = true; (_lignes[0] as Button).text = "Reprendre" if joueur.actif else "Retour"; _titre_menu.text = "Pause" if joueur.actif else "Réglages"
	if not joueur.actif: _montrer_jeu(false)   # ouvert depuis l'écran titre : le menu seul
	_mode_avant = Input.mouse_mode; _pause.visible = true; get_tree().paused = true; Input.mouse_mode = Input.MOUSE_MODE_VISIBLE; _lignes[0].grab_focus()
	for j in Input.get_connected_joypads(): Input.stop_joy_vibration(j)

func fermer_pause() -> void:
	if not _pause.visible: return
	_pause.visible = false; get_tree().paused = false; _enregistrer(); _montrer_jeu(true); visible = joueur.actif
	if not joueur.actif: Input.mouse_mode = _mode_avant
	elif DisplayServer.get_name() != "headless": Input.mouse_mode = Input.MOUSE_MODE_CAPTURED

func _enregistrer() -> void:
	if joueur.retenir_reglages: joueur.enregistrer_reglages({"rendu": rendu, "qualite": qualite, "plein_ecran": plein_ecran, "auto_qualite": auto_qualite}, volumes)

func reglages_charges(c: ConfigFile) -> void:
	rendu = clampi(c.get_value("image", "rendu", 0), 0, RENDUS.size() - 1); qualite = clampi(c.get_value("image", "qualite", 2), 0, 3); plein_ecran = c.get_value("image", "plein_ecran", DisplayServer.window_get_mode() >= DisplayServer.WINDOW_MODE_FULLSCREEN)
	auto_qualite = bool(c.get_value("image", "auto_qualite", true))
	for k: String in volumes: volumes[k] = clampf(float(c.get_value("audio", k, 1.0)), 0.0, 1.0)
	appliquer_volumes.call_deferred()
	if c.has_section("image"): _appliquer_rendu(); _appliquer_qualite.call_deferred()

func _appliquer_qualite() -> void:
	var m := joueur.monde(); if m and m.has_method("qualite"): m.call("qualite", qualite)

func _appliquer_rendu() -> void:
	var v := get_viewport(); var k: float = RENDUS[rendu][1]
	if k < 0.999: v.use_taa = false; v.scaling_3d_mode = Viewport.SCALING_3D_MODE_FSR2; v.fsr_sharpness = 0.3
	else: v.scaling_3d_mode = Viewport.SCALING_3D_MODE_BILINEAR; v.use_taa = true
	v.scaling_3d_scale = k

func _appliquer_ecran() -> void:
	DisplayServer.window_set_mode(DisplayServer.WINDOW_MODE_FULLSCREEN if plein_ecran else DisplayServer.WINDOW_MODE_WINDOWED)
