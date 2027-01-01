class_name ObjetAuSol
extends RigidBody3D
## Objet du sac posé dans le monde (jeté par le joueur, ou placé par la mission : ObjetAuSol.creer("tissu", 2)).

var id := ""
var nombre := 1

static func creer(objet: String, n: int) -> ObjetAuSol:
	var o := ObjetAuSol.new(); o.id = objet; o.nombre = n; return o

func _ready() -> void:
	name = "Objet_" + id; collision_layer = 16; collision_mask = 1 | 16; mass = 0.6; linear_damp = 0.4; angular_damp = 3.0; continuous_cd = true; add_to_group("objets_au_sol")
	var m := ObjetsJoueur.modele(id); add_child(m); var b := boite(m); var f := CollisionShape3D.new(); var s := BoxShape3D.new(); s.size = b.size.max(Vector3.ONE * 0.03); f.shape = s; f.position = b.get_center(); add_child(f)

## Encombrement d'un modèle, toutes pièces comprises.
static func boite(m: Node3D) -> AABB:
	var r := AABB(); var vide := true
	for i: MeshInstance3D in m.find_children("*", "MeshInstance3D", true, false):
		var t := i.transform; var p := i.get_parent() as Node3D
		while p != null and p != m: t = p.transform * t; p = p.get_parent() as Node3D
		var a := t * i.get_aabb(); r = a if vide else r.merge(a); vide = false
	return r

func texte_action() -> String:
	var t: String = ObjetsJoueur.fiche(id).get("nom", "Objet"); return "Prendre : %s" % (t if nombre < 2 else "%s ×%d" % [t, nombre])

func interagir(j: Node3D) -> void:
	if not j.has_method("ajouter_objet"): return
	var pris: int = j.call("ajouter_objet", id, nombre); nombre -= pris
	if nombre <= 0: queue_free()
	elif j.has_method("message"): j.call("message", "Le sac est plein", 1.8)
