extends SceneTree
## Capture brute de la scène de fin et des trois plans de l'intro. « -- sortie »
func _initialize() -> void: _faire()
func _prendre(n: String) -> void:
	await RenderingServer.frame_post_draw
	root.get_texture().get_image().save_png("captures/%s.png" % n)
func _faire() -> void:
	var main: Node = (load("res://main.tscn") as PackedScene).instantiate(); root.add_child(main); current_scene = main
	var t: EcranTitre = null
	while t == null:
		await process_frame
		for c in main.get_children(): if c is EcranTitre: t = c
	for i in 30: await process_frame
	await _prendre("titre")
	t._partir()
	var intro: IntroFilmee = null
	while intro == null:
		await process_frame
		for c in main.get_children(): if c is IntroFilmee: intro = c
	for k in 3:
		intro._i = k; intro._t = 2.5
		for i in 12: await process_frame
		await _prendre("intro_%d" % (k + 1))
	intro._finir()
	while not main.has_node("Mission"): await process_frame
	for i in 20: await process_frame
	await _prendre("jeu_depart")
	var m: Mission = main.get_node("Mission")
	m._allumer_fusee(); m._terminer()
	for i in 75: await process_frame
	await _prendre("fin_plan")
	for i in 110: await process_frame
	await _prendre("fin_ecran")
	quit()
