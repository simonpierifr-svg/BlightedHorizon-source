extends Node3D
## Apparition des infectés : premiers habitants, renouvellement loin et hors de vue, vagues. Poser ce nœud dans la scène principale puis appeler demarrer(monde).
const Infecte := preload("res://infectes/infecte.gd")
const Navigation := preload("res://infectes/navigation.gd")
const Effets := preload("res://infectes/effets.gd")
const MODELES := ["Rodeur", "Femme", "Hazmat", "Ouvrier", "Soldat", "Ecorche"]

@export var nombre_max := 14            ## vivants hors vagues
@export var distance_min := 38.0        ## réapparition jamais plus près
@export var distance_max := 130.0
@export var pause_min := 12.0
@export var pause_max := 30.0
@export var auto := true                ## cherche seul le monde voisin
@export var corps_max := 10

signal vague_finie
var monde: Node3D
var navigation: Navigation
var vivants: Array[Node3D] = []
var corps: Array[Node3D] = []
var tues := 0
var _scene: PackedScene
var _file: Array = []                   # [position, but ou null, foyer]
var _prochaine := 0.0
var _vague_reste := 0
var _relance := 3.0
var _dernier := ""

func _ready() -> void:
	_scene = load("res://infectes/infecte.tscn")
	# chargement avant le jeu, pour ne rien lire sur le disque en pleine partie
	Infecte.precharger()
	Effets.de(self)
	if auto: _chercher.call_deferred()

func _chercher() -> void:
	if monde: return
	for n: Node in get_parent().get_children() + [get_parent()]:
		if n.has_method("lieux_infectes"):
			var l: Array = n.lieux_infectes()
			if l.is_empty() and n.has_signal("pret"): await n.pret
			if monde == null: demarrer(n)
			return

func demarrer(m: Node3D) -> void:
	monde = m; _prochaine = randf_range(pause_min, pause_max)
	cuire_navigation(m)
	var l: Array = m.lieux_infectes().duplicate(); l.shuffle(); var j := _joueur()
	var i := 0
	while _file.size() < nombre_max and not l.is_empty() and i < nombre_max * 3:
		var p: Vector3 = l[i % l.size()]; i += 1
		if j and j.global_position.distance_to(p) < 22.0: continue
		var q: Variant = _place(p, 0.0 if i <= l.size() else 5.0)
		if q != null: _file.append([q, null, p])

## Carte de navigation par tuiles autour du joueur, en arrière-plan.
func cuire_navigation(m: Node3D) -> void:
	if navigation == null: navigation = Navigation.new(); navigation.name = "Navigation"; add_child(navigation)
	navigation.suivi = _joueur(); navigation.demarrer(m)

## Groupe hors de vue, à 45-70 m du centre, qui marche déjà vers lui.
func vague(centre: Vector3, nombre: int) -> void:
	var cam := get_viewport().get_camera_3d(); var j := _joueur(); var bons: Array[Vector3] = []; var secours: Array[Vector3] = []
	var a0 := randf() * TAU
	for i in 40:
		var a := a0 + i * TAU / 40.0 * 7.0; var r := randf_range(48.0, 67.0)
		var q: Variant = _place(centre + Vector3(cos(a), 0, sin(a)) * r, 0.0)
		if q == null: continue
		if j and j.global_position.distance_to(q) < 30.0: continue
		if _vu(q, cam): secours.append(q)
		else: bons.append(q)
		if bons.size() >= 5: break
	var l := bons if not bons.is_empty() else secours
	if l.is_empty(): push_warning("vague : aucune place trouvée autour de %s" % centre); return
	# un gros groupe arrive de deux côtés
	var foyers := [l[0]] if nombre < 7 or l.size() < 2 else [l[0], l[1]]
	for i in nombre:
		var f: Vector3 = foyers[i % foyers.size()]; var q: Variant = null
		for e in 14:
			var c := f + Vector3(randf_range(-1, 1), 0, randf_range(-1, 1)) * (3.0 + e * 0.35)
			var d := Vector2(c.x - centre.x, c.z - centre.z)
			if d.length() < 45.0: d = d.normalized() * 45.5
			elif d.length() > 70.0: d = d.normalized() * 69.5
			q = _place(Vector3(centre.x + d.x, c.y, centre.z + d.y), 0.0)
			if q != null and (bons.is_empty() or not _vu(q, cam)): break
			q = null
		if q == null: q = f
		_file.append([q, centre + Vector3(randf_range(-2.5, 2.5), 0, randf_range(-2.5, 2.5)), f]); _vague_reste += 1

func _joueur() -> Node3D: return get_tree().get_first_node_in_group("joueur") as Node3D

func _place(p: Vector3, flou: float) -> Variant:
	var e := get_world_3d().direct_space_state
	for i in 6:
		var q := p + Vector3(randf_range(-flou, flou), 0, randf_range(-flou, flou))
		var h: float = monde.hauteur(q.x, q.z) if is_instance_valid(monde) and monde.has_method("hauteur") else p.y
		# un point donné à l'étage ou sur un plancher reste à sa hauteur
		var haut := maxf(h, p.y) if flou == 0.0 and absf(p.y - h) < 8.0 and p.y > h else h
		var r := e.intersect_ray(PhysicsRayQueryParameters3D.create(Vector3(q.x, haut + 1.2, q.z), Vector3(q.x, haut - 2.5, q.z), 1))
		if r.is_empty() or r.normal.y < 0.75: continue
		if r.position.y < -0.1: continue
		var s := PhysicsShapeQueryParameters3D.new(); var c := CapsuleShape3D.new(); c.radius = 0.3; c.height = 1.5; s.shape = c; s.collision_mask = 1; s.transform.origin = r.position + Vector3.UP * 1.15
		if e.intersect_shape(s, 1).is_empty(): return r.position + Vector3.UP * 0.02
		if flou == 0.0: flou = 0.8
	return null

func _vu(p: Vector3, cam: Camera3D) -> bool:
	if cam == null: return false
	if not cam.is_position_in_frustum(p + Vector3.UP) and not cam.is_position_in_frustum(p + Vector3.UP * 1.8): return false
	for h: float in [0.5, 1.7]:
		if get_world_3d().direct_space_state.intersect_ray(PhysicsRayQueryParameters3D.create(cam.global_position, p + Vector3.UP * h, 1)).is_empty(): return true
	return false

func _physics_process(dt: float) -> void:
	# une naissance au plus toutes les trois images
	if not _file.is_empty() and Engine.get_physics_frames() % 3 == 0: _naitre(_file.pop_front())
	_relance -= dt
	if _relance <= 0.0: # un membre de la vague distrait en route reprend son chemin
		_relance = 3.0
		for v: Node3D in vivants:
			if is_instance_valid(v) and v.has_meta("vague") and v.etat == Infecte.Etat.ERRER and v.global_position.distance_to(v.get_meta("vague")) > 12.0: v.viser(v.get_meta("vague"), true)
	if monde == null or not auto: return
	_prochaine -= dt
	if _prochaine <= 0.0: _prochaine = randf_range(pause_min, pause_max); _renouveler()

func _renouveler() -> void:
	var j := _joueur()
	if j == null: return
	var cam := get_viewport().get_camera_3d()
	# les errants oubliés très loin laissent leur place
	for v: Node3D in vivants.duplicate():
		if v.etat == Infecte.Etat.ERRER and v.global_position.distance_to(j.global_position) > distance_max + 40.0 and not _vu(v.global_position, cam): vivants.erase(v); v.queue_free()
	if vivants.size() + _file.size() >= nombre_max: return
	var l: Array = monde.lieux_infectes().duplicate(); l.shuffle()
	for p: Vector3 in l:
		var d := p.distance_to(j.global_position)
		if d < distance_min or d > distance_max or _vu(p, cam): continue
		var q: Variant = _place(p, 2.0)
		if q != null and not _vu(q, cam): _file.append([q, null, p]); return

func _naitre(f: Array) -> void:
	var i := _scene.instantiate() as Infecte
	var m: String = MODELES.pick_random()
	while m == _dernier: m = MODELES.pick_random()
	_dernier = m; i.modele = m; i.monde = monde; i.joueur = _joueur(); i.position = global_transform.affine_inverse() * (f[0] as Vector3)
	i.rotation.y = randf() * TAU
	if f[1] != null: var v: Vector3 = f[1] - f[0]; i.rotation.y = atan2(-v.x, -v.z)
	add_child(i)
	i.foyer = f[2]; vivants.append(i)
	if f[1] != null: i.viser(f[1], true); i.set_meta("vague", f[1])
	i.tue.connect(_mort.bind(i))

func _mort(i: Node3D) -> void:
	tues += 1; vivants.erase(i); corps.append(i)
	if i.has_meta("vague"):
		_vague_reste -= 1
		if _vague_reste <= 0: _vague_reste = 0; vague_finie.emit()
	corps = corps.filter(func(c: Variant) -> bool: return is_instance_valid(c))
	if corps.size() > corps_max: corps.pop_front().duree_corps = 0.0 # s'effacera dès que personne ne regarde
