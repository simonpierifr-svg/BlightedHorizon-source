extends SceneTree
## Essai sans image sur l'île : fûts, souffle, réaction en chaîne, cocktail, volumes.
class Cible extends CharacterBody3D:
	var recu := 0.0
	func toucher(d: float, _p: Vector3, _v: Vector3, _o: String, _f: float) -> void: recu += d
	func entendre(_p: Vector3, _r: float) -> void: pass
var bon := 0
var tout := 0
func v(n: String, c: bool, d: Variant = "") -> void:
	tout += 1; bon += int(c); print("BH_FUT ", "OK   " if c else "RATE ", n, " ", d)
func t(s: float) -> void:
	for i in int(s * 60.0): await physics_frame
func _initialize() -> void: _faire()
func _faire() -> void:
	load("res://main.gd").set("_intro_vue", true); change_scene_to_file("res://main.tscn")
	while current_scene == null or not current_scene.has_node("Mission"): await process_frame
	var j: Node3D = current_scene.joueur; var futs := get_nodes_in_group("futs"); v("fûts armés", futs.size() == 6, futs.size())
	v("volumes : deux bus", AudioServer.get_bus_index("Son") > 0 and AudioServer.get_bus_index("Musique") > 0, [current_scene.get_node("Mission")._tension.bus])
	var camp: Vector3 = current_scene.monde.lieu("camp").origin; futs = futs.filter(func(f: Node3D) -> bool: return f.global_position.distance_to(camp) < 25.0); v("trois au camp", futs.size() == 3)
	var f: Node3D = futs[0]; var p := f.global_position
	var c := Cible.new(); c.add_to_group("infectes"); root.add_child(c); c.global_position = p + Vector3(2.0, 0.1, 0.5)
	var loin := Cible.new(); loin.add_to_group("infectes"); root.add_child(loin); loin.global_position = p + Vector3(12, 0, 0)
	j.teleporter(Transform3D(Basis(), p + Vector3(0, 0.3, 4.2))); await t(0.5)
	var d: Vector3 = (p + Vector3.UP * 0.5 - j.camera.global_position).normalized(); var h: Dictionary = j._rayon(j.camera.global_position, d, 30.0); v("la balle touche un fût", h.collider is FutExplosif)
	var s0: float = j.sante; h.collider.toucher(40.0, p, d, "", 1.0); await t(0.5); v("une balle ne suffit pas", is_instance_valid(f) and get_nodes_in_group("futs").size() == 6)
	h.collider.toucher(60.0, p, d, "", 1.0); await t(1.5)
	v("réaction en chaîne", get_nodes_in_group("futs").size() == 3, get_nodes_in_group("futs").size()); v("souffle sur l'infecté proche", c.recu > 120.0, c.recu); v("rien à 12 m", loin.recu == 0.0); v("le joueur est blessé", j.sante < s0, [s0, j.sante])
	var r: Node3D = get_nodes_in_group("futs").filter(func(x: Node3D) -> bool: return x.global_position.distance_to(current_scene.monde.lieu("route").origin) < 15.0)[0]
	var feu := FeuAuSol.allumer(current_scene.monde, r.global_position + Vector3(1.0, 0.3, 0)); await t(5.0); v("le cocktail fait exploser un fût", get_nodes_in_group("futs").size() == 1, get_nodes_in_group("futs").size())
	await t(5.0); v("le feu se retire", not is_instance_valid(feu))
	print("BH_FUT BILAN ", bon, " / ", tout); quit()
