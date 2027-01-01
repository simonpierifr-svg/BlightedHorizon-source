class_name Fluidite
extends Node
## Baisse l'image par paliers si le jeu passe durablement sous SEUIL images par seconde. Ne remonte jamais seul, pour éviter le va-et-vient.

signal palier_change(p: int)
const SEUIL := 50.0
const FENETRE := 4.0
## qualité (0 basse à 3 ultra), rendu (0 natif, 1 FSR qualité, 2 équilibré, 3 performance)
const PALIERS: Array = [[2, 0], [2, 1], [1, 1], [1, 2], [0, 2], [0, 3]]
var joueur: Node3D
var _durees: PackedFloat32Array = []
var _somme: float = 0.0
var _repos: float = 4.0

func _process(delta: float) -> void:
	if joueur == null or not is_instance_valid(joueur) or not bool(joueur.get("actif")) or get_tree().paused:
		_vider(2.0)
		return
	if _repos > 0.0:
		_repos -= delta
		return
	mesurer(delta)

func _vider(r: float) -> void:
	_durees.clear()
	_somme = 0.0
	_repos = r

func mesurer(delta: float) -> void:
	_durees.append(delta)
	_somme += delta
	if _somme < FENETRE:
		return
	# médiane : un à-coup isolé ne compte pas
	_durees.sort()
	var ips := 1.0 / maxf(_durees[_durees.size() >> 1], 0.0001)
	_vider(0.0)
	if ips < SEUIL:
		baisser()

func baisser() -> void:
	var i: Object = joueur.get("interface") as Object
	if i == null or i.get("auto_qualite") != true:
		return
	var q := int(i.get("qualite"))
	var r := int(i.get("rendu"))
	for p in PALIERS.size():
		var c: Array = PALIERS[p]
		# premier palier qui n'augmente rien et baisse quelque chose
		if int(c[0]) <= q and int(c[1]) >= r and (int(c[0]) < q or int(c[1]) > r):
			i.set("qualite", c[0])
			i.set("rendu", c[1])
			i.call("_appliquer_qualite")
			i.call("_appliquer_rendu")
			i.call("_enregistrer")
			_vider(3.0)
			palier_change.emit(p)
			return
