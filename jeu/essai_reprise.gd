extends SceneTree
## Partie réelle sans image : jouer, enregistrer, quitter, relancer, « Continuer ». À lancer avec un XDG_DATA_HOME à part.
var bon := 0
var tout := 0
func v(n: String, c: bool, d: Variant = "") -> void:
	tout += 1; bon += int(c); print("BH_REP ", "OK   " if c else "RATE ", n, " ", d)
func croix() -> void:
	for p: bool in [true, false]:
		var e := InputEventJoypadButton.new(); e.button_index = JOY_BUTTON_A; e.pressed = p; e.pressure = float(p); Input.parse_input_event(e)
		for i in 6: await process_frame
func partie() -> Node:
	change_scene_to_file("res://main.tscn"); await process_frame; await process_frame
	var n := 0
	while (current_scene == null or not current_scene.has_node("Mission")) and n < 200: n += 1; await croix()
	for i in 30: await process_frame
	return current_scene
func _initialize() -> void: _faire()
func _faire() -> void:
	Sauvegarde.effacer(); var s := await partie(); var m: Mission = s.get_node("Mission"); var j: Node3D = s.joueur
	v("nouvelle partie", m.etape == 0 and not Sauvegarde.existe() or Sauvegarde.lire().mission.etape == 0)
	m.batterie = true; m._pris.append("batterie"); j.ajouter_objet("tissu", 3); j.sante = 61.0; j.teleporter(s.monde.lieu("maison")); m._aller(Mission.Etape.CHERCHER); for i in 10: await process_frame
	var p := j.global_position; v("enregistrée", Sauvegarde.existe() and int(Sauvegarde.lire().mission.etape) == 1)
	s.get_script().set("_intro_vue", false)   # comme un jeu relancé
	s = await partie(); m = s.get_node("Mission"); j = s.joueur
	v("étape et batterie reprises", m.etape == 1 and m.batterie, m.etape); v("place reprise", j.global_position.distance_to(p) < 1.5, j.global_position - p); v("santé et sac repris", absf(j.sante - 61.0) < 5.0 and j.compter("tissu") == 3, [j.sante, j.compter("tissu")])
	v("heure reprise en moins de 3 s", s.monde.heure_actuelle > 20.0, s.monde.heure_actuelle); v("la batterie n'est plus sur la route", m.get_children().filter(func(c: Node) -> bool: return c is ObjetMission and c.texte == "Prendre la batterie").is_empty())
	v("joueur actif", j.actif); Sauvegarde.effacer(); print("BH_REP BILAN ", bon, " / ", tout); quit()
