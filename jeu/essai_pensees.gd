# Essai dans la vraie île : chaque pensée, chaque message capté, le rappel et l'avertissement de l'appel sont bien dits à voix haute.
extends SceneTree
var n := 0; var ok := 0
func v(t: String, c: bool) -> void: n += 1; ok += int(c); print("BH_ESSAI ", "OK " if c else "RATE ", t)
func att(s: float) -> void: for i in int(s * 30.0): await physics_frame
func _initialize() -> void:
	Sauvegarde.chemin = "user://essai_pensees.json"; Sauvegarde.effacer(); load("res://main.gd").set("_intro_vue", true); change_scene_to_file("res://main.tscn")
	while current_scene == null or not current_scene.has_node("Mission"): await process_frame
	var m: Mission = current_scene.get_node("Mission"); var j: Node3D = current_scene.joueur; var w: Node3D = current_scene.monde
	current_scene.meute.process_mode = Node.PROCESS_MODE_DISABLED
	for i in get_nodes_in_group("infectes"): i.queue_free()
	for r: Array in Recit.REMARQUES:
		m._aller(Recit.rang(r[4])); j.teleporter(Transform3D(Basis(), Vector3(r[1], w.hauteur(r[1], r[2]) + 0.2, r[2]))); m._dits.clear(); m._t_dit = 0.0; await att(0.8); v("pensée " + str(r[0]), Voix.dites.has(r[6]))
	for o: Array in Recit.ONDES:
		m._aller(Recit.rang(o[1])); j.teleporter(Transform3D(Basis(), Vector3(47, w.hauteur(47, -50) + 0.2, -50))); for x: Array in Recit.ONDES: if x != o and not x[0] in m._pris: m._pris.append(x[0])
		m._pris.erase(o[0]); m._dits.clear(); m._t_dit = 0.0; m._t = float(o[2]); await att(0.8); v("onde " + str(o[0]), Voix.dites.has(o[3]))
	m._aller(Recit.rang("sentier")); m._dits.clear(); m._t_dit = 0.0; m._t = 0.0; m._mieux = -1.0; m._t_perdu = 60.0; await att(0.6); v("rappel du chemin", Voix.dites.has(Recit.ETAPES[Recit.rang("sentier")].rappel))
	m._aller(Recit.rang("tenir")); await att(0.5); v("signal trop loin", Voix.dites.has("Le signal faiblit. Revenez au camp."))
	m._lire("registre"); await process_frame; await create_timer(1.2, true).timeout; v("feuille lue à voix haute, jeu en pause", paused and m.lecture._voix.playing); m.lecture.fermer(); await create_timer(0.8, true).timeout; v("la lecture s'arrête avec la feuille", not paused and m.lecture == null)
	print("BH_ESSAI total %d/%d" % [ok, n]); quit()
