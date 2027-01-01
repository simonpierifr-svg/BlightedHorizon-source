extends SceneTree
## Image de l'écran de résultats, dans un faux monde (rapide).
const E := preload("res://jeu/essai_mission.gd")
func _initialize() -> void: _faire()
func _faire() -> void:
	await process_frame
	var mo := E.FauxMonde.new(); var j := E.FauxJoueur.new(); var me := E.FausseMeute.new()
	root.add_child(mo); root.add_child(j); root.add_child(me)
	var m := Mission.new(); root.add_child(m); EntreesJoueur.installer(); m.lancer(mo, j, me); m.duree = 327.0; m.tues = 36
	m._terminer()
	for i in 45: await process_frame
	await RenderingServer.frame_post_draw
	root.get_texture().get_image().save_png("captures/fin_ecran.png"); quit()
