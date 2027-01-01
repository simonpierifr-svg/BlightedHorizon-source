class_name ObjetMission
extends StaticBody3D
## Objet que le joueur peut prendre ou utiliser (couche 5). Le modèle est posé sur le point donné.

signal utilise(joueur: Node3D)
var texte: String = ""
var actif: bool = true
var a_prendre: bool = true
## vide, ou fonction(joueur) -> bool : false laisse l'objet en place
var accepter: Callable

static func creer(modele: String, texte_: String, taille: Vector3, prendre: bool = true, echelle: float = 1.0) -> ObjetMission:
	var o := ObjetMission.new()
	o.texte = texte_
	o.a_prendre = prendre
	o.collision_layer = 1 << 4
	o.collision_mask = 0
	var f := CollisionShape3D.new()
	var b := BoxShape3D.new()
	b.size = taille.max(Vector3.ONE * 0.22)
	f.shape = b
	f.position.y = b.size.y * 0.5
	o.add_child(f)
	var chemin := "res://import/%s/%s.gltf" % [modele, modele]
	if modele != "" and ResourceLoader.exists(chemin):
		var m := (load(chemin) as PackedScene).instantiate() as Node3D
		m.scale = Vector3.ONE * echelle
		o.add_child(m)
	return o

func texte_action() -> String:
	return texte if actif else ""

func interagir(joueur: Node3D) -> void:
	if not actif:
		return
	if accepter.is_valid() and not accepter.call(joueur):
		return
	if a_prendre:
		actif = false
		var s := AudioStreamPlayer3D.new()
		s.stream = load("res://sons/ui/Pickup.ogg")
		get_parent().add_child(s)
		s.global_position = global_position
		s.finished.connect(s.queue_free)
		s.play()
	utilise.emit(joueur)
	if a_prendre:
		queue_free()
