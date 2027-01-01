class_name FutExplosif
extends StaticBody3D
## Fût d'essence rouge : trois balles de fusil ou une flamme le font exploser. Script posé sur les fûts du décor par armer().

const Effets := preload("res://effets_jeu/effets_sol.gd")
const RAYON := 6.0
var resistance: float = 90.0
var _fini: bool = false

static func armer(monde: Node3D) -> int:
	var n := 0
	var lieux: Node = monde.get("lieux") as Node
	if lieux == null:
		return 0
	if lieux.has_method("pose"):
		var r: Transform3D = monde.call("lieu", "route")
		for d: Vector2 in [Vector2(5.2, 3.4), Vector2(5.9, 3.0)]:
			lieux.call("pose", "Barrel_01", Vector2(r.origin.x + d.x, r.origin.z + d.y), d.x, {})
	# les doublons sont renommés par Godot : on reconnaît le modèle, pas le nom
	for m: Node in lieux.find_children("*", "Node3D", true, false):
		if not m.scene_file_path.ends_with("/Barrel_01.gltf"):
			continue
		var c := m.get_parent()
		if not c is StaticBody3D:
			continue
		c.set_script(load("res://jeu/fut.gd"))
		c.add_to_group("futs")
		n += 1
	return n

func toucher(degats: float, _point: Vector3, _dir: Vector3, _os: String = "", _force: float = 0.0) -> void:
	resistance -= degats
	if resistance <= 0.0 and not _fini:
		_fini = true
		# laisse finir le tir en cours, et décale les explosions en chaîne
		get_tree().create_timer(randf_range(0.05, 0.22)).timeout.connect(_exploser)

func _exploser() -> void:
	var p := global_position
	var parent := get_parent() as Node3D
	Effets.explosion(parent, p, 3.6)
	Effets.feu(parent, p, 1.3, 7.0)
	if Casse.moi:
		Casse.moi.souffle(p + Vector3.UP * 0.5, 6.0, 900.0)
		CasseObjets.eclats(self)
	hide()
	collision_layer = 0
	get_tree().call_group("infectes", "entendre", p, 90.0)
	for g: String in ["infectes", "joueur", "futs"]:
		for n: Node in get_tree().get_nodes_in_group(g):
			var c := n as Node3D
			if c == null or c == self or not c.has_method("toucher"):
				continue
			var v := c.global_position - p
			var d := v.length()
			if d > RAYON * (2.5 if g == "joueur" else 1.0):
				continue
			if g == "joueur" and c.has_method("secouer"):
				c.call("secouer", 1.0 - d / (RAYON * 2.5))
			if d > RAYON or not _expose(p, c):
				continue
			var k := 1.0 - d / RAYON
			var dir := Vector3(v.x, 0.35, v.z).normalized()
			c.call("toucher", (70.0 if g == "joueur" else 260.0) * k, c.global_position + Vector3.UP, dir, "", 14.0 * k)
	queue_free()

## Un mur entre le fût et la cible protège.
func _expose(p: Vector3, c: Node3D) -> bool:
	var q := PhysicsRayQueryParameters3D.create(p + Vector3.UP * 0.7, c.global_position + Vector3.UP * 0.9, 1)
	var h := get_world_3d().direct_space_state.intersect_ray(q)
	return h.is_empty() or h.collider == c
