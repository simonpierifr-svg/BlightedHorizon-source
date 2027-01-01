extends SceneTree
## Capture brute de la scène de fin et des trois plans de l'intro. Lancer avec --fixed-fps 6 ; « -- fin » : scène de fin seule
func _initialize() -> void: _faire()
func _prendre(n: String) -> void:
	await RenderingServer.frame_post_draw
	root.get_texture().get_image().save_png("captures/%s.png" % n)
func _faire() -> void:
	root.mode = Window.MODE_WINDOWED; root.size = Vector2i(960, 540)
	var main: Node = (load("res://main.tscn") as PackedScene).instantiate(); root.add_child(main); current_scene = main
	var t: EcranTitre = null
	while t == null:
		await process_frame
		for c in main.get_children(): if c is EcranTitre: t = c
	for i in 3: await process_frame
	t._partir()
	var intro: IntroFilmee = null
	while intro == null:
		await process_frame
		for c in main.get_children(): if c is IntroFilmee: intro = c
	for k in ([] if OS.get_cmdline_user_args().has("fin") else [0, 1, 2]):
		root.size = Vector2i(960, 540); intro._i = k; intro._t = 2.5
		for i in 12: await process_frame
		await _prendre("intro_%d" % (k + 1))
	intro._finir()
	while not main.has_node("Mission"): await process_frame
	for i in 4: await process_frame
	await _prendre("jeu_depart")
	var m: Mission = main.get_node("Mission")
	m._allumer_fusee(); m._terminer()
	for i in 18: await process_frame
	await _prendre("fin_plan")
	for i in 26: await process_frame
	await _prendre("fin_ecran")
	quit()
