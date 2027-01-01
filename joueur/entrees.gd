class_name EntreesJoueur
extends RefCounted
## Crée les actions du jeu dans InputMap (manette PS5 d'abord, clavier par touches physiques, souris).

static var manette_active := false  ## dernier appareil utilisé (pour les symboles affichés)
static var _fait := false

static func installer() -> void:
	if _fait: return
	_fait = true
	# déplacement : ZQSD sur un clavier AZERTY = positions physiques WASD
	_action("avancer", 0.15, [_touche(KEY_W), _touche(KEY_UP), _axe(JOY_AXIS_LEFT_Y, -1)])
	_action("reculer", 0.15, [_touche(KEY_S), _touche(KEY_DOWN), _axe(JOY_AXIS_LEFT_Y, 1)])
	_action("gauche", 0.15, [_touche(KEY_A), _touche(KEY_LEFT), _axe(JOY_AXIS_LEFT_X, -1)])
	_action("droite", 0.15, [_touche(KEY_D), _touche(KEY_RIGHT), _axe(JOY_AXIS_LEFT_X, 1)])
	_action("regarder_haut", 0.02, [_axe(JOY_AXIS_RIGHT_Y, -1)])
	_action("regarder_bas", 0.02, [_axe(JOY_AXIS_RIGHT_Y, 1)])
	_action("regarder_gauche", 0.02, [_axe(JOY_AXIS_RIGHT_X, -1)])
	_action("regarder_droite", 0.02, [_axe(JOY_AXIS_RIGHT_X, 1)])
	_action("viser", 0.3, [_souris(MOUSE_BUTTON_RIGHT), _axe(JOY_AXIS_TRIGGER_LEFT, 1)])
	_action("tirer", 0.35, [_souris(MOUSE_BUTTON_LEFT), _axe(JOY_AXIS_TRIGGER_RIGHT, 1)])
	_action("objet_precedent", 0.5, [_souris(MOUSE_BUTTON_WHEEL_UP), _bouton(JOY_BUTTON_LEFT_SHOULDER)])
	_action("objet_suivant", 0.5, [_souris(MOUSE_BUTTON_WHEEL_DOWN), _bouton(JOY_BUTTON_RIGHT_SHOULDER)])
	_action("recharger", 0.5, [_touche(KEY_R), _bouton(JOY_BUTTON_X)])
	_action("sauter", 0.5, [_touche(KEY_SPACE), _bouton(JOY_BUTTON_A)])
	_action("accroupir", 0.5, [_touche(KEY_C), _touche(KEY_CTRL), _bouton(JOY_BUTTON_B)])
	_action("courir", 0.5, [_touche(KEY_SHIFT), _bouton(JOY_BUTTON_LEFT_STICK)])
	_action("crosse", 0.5, [_touche(KEY_V), _bouton(JOY_BUTTON_RIGHT_STICK)])
	_action("interagir", 0.5, [_touche(KEY_E), _bouton(JOY_BUTTON_Y)])
	_action("lampe", 0.5, [_touche(KEY_F), _bouton(JOY_BUTTON_DPAD_UP)])
	_action("pause", 0.5, [_touche(KEY_ESCAPE), _bouton(JOY_BUTTON_START)])
	# sac (ouvert sans pause) et raccourcis : bas = se soigner, droite = cocktail
	_action("sac", 0.5, [_touche(KEY_TAB), _bouton(JOY_BUTTON_TOUCHPAD), _bouton(JOY_BUTTON_BACK)])
	_action("soigner", 0.5, [_touche(KEY_H), _bouton(JOY_BUTTON_DPAD_DOWN)])
	_action("cocktail", 0.5, [_touche(KEY_G), _bouton(JOY_BUTTON_DPAD_RIGHT)])
	_action("sac_haut", 0.5, [_touche(KEY_UP), _bouton(JOY_BUTTON_DPAD_UP)]); _action("sac_bas", 0.5, [_touche(KEY_DOWN), _bouton(JOY_BUTTON_DPAD_DOWN)])
	_action("sac_gauche", 0.5, [_touche(KEY_LEFT), _bouton(JOY_BUTTON_DPAD_LEFT)]); _action("sac_droite", 0.5, [_touche(KEY_RIGHT), _bouton(JOY_BUTTON_DPAD_RIGHT)])
	_action("sac_utiliser", 0.5, [_touche(KEY_ENTER), _touche(KEY_KP_ENTER), _bouton(JOY_BUTTON_A)]); _action("sac_jeter", 0.5, [_touche(KEY_G), _touche(KEY_DELETE), _bouton(JOY_BUTTON_X)])
	_action("sac_fermer", 0.5, [_bouton(JOY_BUTTON_B)])
	_action("sac_onglet_g", 0.5, [_touche(KEY_Q), _bouton(JOY_BUTTON_LEFT_SHOULDER)]); _action("sac_onglet_d", 0.5, [_touche(KEY_E), _bouton(JOY_BUTTON_RIGHT_SHOULDER)])
	for i in 4: _action("objet_%d" % (i + 1), 0.5, [_touche((KEY_1 + i) as Key)])
	# navigation des menus entièrement à la manette
	_ajoute("ui_accept", _bouton(JOY_BUTTON_A)); _ajoute("ui_cancel", _bouton(JOY_BUTTON_B))
	_ajoute("ui_up", _bouton(JOY_BUTTON_DPAD_UP)); _ajoute("ui_down", _bouton(JOY_BUTTON_DPAD_DOWN))
	_ajoute("ui_left", _bouton(JOY_BUTTON_DPAD_LEFT)); _ajoute("ui_right", _bouton(JOY_BUTTON_DPAD_RIGHT))
	_ajoute("ui_up", _axe(JOY_AXIS_LEFT_Y, -1)); _ajoute("ui_down", _axe(JOY_AXIS_LEFT_Y, 1))
	_ajoute("ui_left", _axe(JOY_AXIS_LEFT_X, -1)); _ajoute("ui_right", _axe(JOY_AXIS_LEFT_X, 1))

## Note le dernier appareil utilisé ; à appeler avec chaque évènement.
static func noter(e: InputEvent) -> void:
	if e is InputEventJoypadButton: manette_active = true
	elif e is InputEventJoypadMotion: if absf((e as InputEventJoypadMotion).axis_value) > 0.4: manette_active = true
	elif e is InputEventKey or e is InputEventMouseButton: manette_active = false
	elif e is InputEventMouseMotion: if (e as InputEventMouseMotion).relative.length() > 4.0: manette_active = false

static func _action(nom: StringName, zone: float, evs: Array) -> void:
	if not InputMap.has_action(nom): InputMap.add_action(nom, zone)
	for e: InputEvent in evs: InputMap.action_add_event(nom, e)

static func _ajoute(nom: StringName, e: InputEvent) -> void:
	if not InputMap.has_action(nom): InputMap.add_action(nom, 0.5)
	for x in InputMap.action_get_events(nom): if x.is_match(e): return
	InputMap.action_add_event(nom, e)

static func _touche(k: Key) -> InputEventKey:
	var e := InputEventKey.new(); e.physical_keycode = k; e.device = -1; return e
static func _souris(b: MouseButton) -> InputEventMouseButton:
	var e := InputEventMouseButton.new(); e.button_index = b; e.device = -1; return e
static func _bouton(b: JoyButton) -> InputEventJoypadButton:
	var e := InputEventJoypadButton.new(); e.button_index = b; e.device = -1; return e
static func _axe(a: JoyAxis, v: float) -> InputEventJoypadMotion:
	var e := InputEventJoypadMotion.new(); e.axis = a; e.axis_value = v; e.device = -1; return e
