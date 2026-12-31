extends SceneTree
## Vérifie l'écran titre sur la vraie île : focus, réglages, retour, Jouer. Avec « -- photo » : capture brute.
func _initialize() -> void: _faire()
func _touche(b: int) -> void:
	for p: bool in [true, false]:
		var e := InputEventJoypadButton.new(); e.button_index = b as JoyButton; e.pressed = p; e.pressure = 1.0 if p else 0.0
		Input.parse_input_event(e)
		for i in 3: await process_frame
func _faire() -> void:
	var main: Node = (load("res://main.tscn") as PackedScene).instantiate(); root.add_child(main); current_scene = main
	var t: Node = null
	for i in 3000:
		await process_frame
		for c in main.get_children(): if c is EcranTitre: t = c
		if t: break
	print("titre présent : ", t != null)
	for i in 40: await process_frame
	if OS.get_cmdline_user_args().has("photo"):
		await RenderingServer.frame_post_draw
		root.get_texture().get_image().save_png("captures/titre.png"); quit(); return
	print("focus : ", (root.gui_get_focus_owner() as Button).text)
	await _touche(JOY_BUTTON_DPAD_DOWN); print("bas : ", (root.gui_get_focus_owner() as Button).text)
	await _touche(JOY_BUTTON_A); print("réglages ouverts : ", main.joueur.interface.pause_ouverte(), " ", (root.gui_get_focus_owner() as Button).text)
	await _touche(JOY_BUTTON_B); print("réglages fermés : ", not main.joueur.interface.pause_ouverte(), " focus ", (root.gui_get_focus_owner() as Button).text, " actif ", main.joueur.actif)
	await _touche(JOY_BUTTON_DPAD_UP); await _touche(JOY_BUTTON_A)
	for i in 60: await process_frame
	var intro := false
	for c in main.get_children(): if c is IntroFilmee: intro = true
	print("intro lancée : ", intro); quit()
