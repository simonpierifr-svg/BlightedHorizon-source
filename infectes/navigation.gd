extends Node
## Carte de navigation par tuiles autour du joueur, cuite en arrière-plan (Recast) à partir des hauteurs du monde et des corps de la couche 1.
const TUILE := 24.0
const MARGE := 1.5
const RAYON := 2            ## tuiles autour de celle du joueur (2 = 120 m de côté)
const PAS := 1.0            ## maille du terrain
const CELLULE := 0.125       ## assez fin pour les portes (1,2 m) et les escaliers (1 m)
const ECHELLE := 0.25       ## finesse de fusion des sommets
const BUDGET_US := 700      ## temps maximal par image sur le fil principal

signal tuile_prete(c: Vector2i)
var monde: Node3D
var suivi: Node3D           ## joueur
var regions := {}           ## Vector2i -> RID
var cuites := 0
var retires := 0            ## polygones écartés par _nettoyer
var pire_us := 0            ## pire image sur le fil principal
var pire_ou := ""
var etape_nom := ""
var _file: Array[Vector2i] = []
var _en_cours := false
var _tuile := Vector2i.ZERO ## celle qui est en cours
var _etape: Dictionary = {}
var _centre := Vector2i(99999, 0)
var _faces := {}            ## forme (RID) -> triangles
var _attente := 4
var _tache := -1

func demarrer(m: Node3D) -> void:
	monde = m; var carte := m.get_world_3d().navigation_map # réglée avant la première tuile
	NavigationServer3D.map_set_cell_size(carte, CELLULE); NavigationServer3D.map_set_cell_height(carte, CELLULE); NavigationServer3D.map_set_merge_rasterizer_cell_scale(carte, ECHELLE)
	_attente = 4; _centre = Vector2i(99999, 0); set_physics_process(true)
func prete_en(p: Vector3) -> bool: return regions.has(_case(p))
func _case(p: Vector3) -> Vector2i: return Vector2i(floori(p.x / TUILE), floori(p.z / TUILE))

func _ready() -> void: add_to_group("navigation"); set_physics_process(monde != null)
## décor cassé : les tuiles touchées sont recuites dès que possible, l'ancienne carte sert en attendant
func refaire(points: Array) -> void:
	for p: Vector3 in points:
		for x in [-MARGE, MARGE]: for z in [-MARGE, MARGE]:
			var c := _case(p + Vector3(x, 0, z))
			if (regions.has(c) or (_en_cours and c == _tuile)) and not c in _file: _file.push_front(c)

func _physics_process(_dt: float) -> void:
	if not is_instance_valid(monde): return
	if _attente > 0: _attente -= 1; return
	var t0 := Time.get_ticks_usec()
	if not is_instance_valid(suivi): suivi = get_tree().get_first_node_in_group("joueur")
	var p := suivi.global_position if is_instance_valid(suivi) else Vector3.ZERO
	var c := _case(p)
	if c != _centre: _centre = c; _planifier()
	if not _en_cours and not _file.is_empty(): _commencer(_file.pop_front())
	elif not _etape.is_empty(): _avancer(t0)
	var us := Time.get_ticks_usec() - t0
	if us > pire_us: pire_us = us; pire_ou = etape_nom

func _planifier() -> void:
	_file.clear()
	for x in range(-RAYON, RAYON + 1): for y in range(-RAYON, RAYON + 1):
		var c := _centre + Vector2i(x, y)
		if not regions.has(c) and not (_en_cours and c == _tuile): _file.append(c) # jamais deux fois la même tuile
	_file.sort_custom(func(a: Vector2i, b: Vector2i) -> bool: return (a - _centre).length_squared() < (b - _centre).length_squared())
	for c: Vector2i in regions.keys():
		if maxi(absi(c.x - _centre.x), absi(c.y - _centre.y)) > RAYON + 1: NavigationServer3D.free_rid(regions[c]); regions.erase(c)

func _commencer(c: Vector2i) -> void:
	_en_cours = true; _tuile = c
	var n := int((TUILE + 2.0 * MARGE) / PAS) + 1
	var h := PackedFloat32Array(); h.resize(n * n)
	_etape = {"c": c, "n": n, "i": 0, "h": h, "src": NavigationMeshSourceGeometryData3D.new(), "formes": [], "f": -1, "min": 1e9, "max": -1e9}

func _avancer(t0: int) -> void:
	var e := _etape; var c: Vector2i = e.c; var n: int = e.n; var ox := c.x * TUILE - MARGE; var oz := c.y * TUILE - MARGE
	var esp := (monde as Node3D).get_world_3d().direct_space_state
	etape_nom = "hauteurs"
	if e.i < n * n: # 1. relevé des hauteurs
		var h: PackedFloat32Array = e.h; var par_code := monde.has_method("hauteur")
		while e.i < n * n:
			var x: float = ox + (e.i % n) * PAS; var z: float = oz + (e.i / n) * PAS; var y := -1000.0
			if par_code: y = monde.hauteur(x, z)
			else:
				var r := esp.intersect_ray(PhysicsRayQueryParameters3D.create(Vector3(x, 200, z), Vector3(x, -100, z), 1))
				if not r.is_empty(): y = r.position.y
			h[e.i] = y; e.i += 1
			if y > -900.0: e.min = minf(e.min, y); e.max = maxf(e.max, y)
			if e.i % 16 == 0 and Time.get_ticks_usec() - t0 > BUDGET_US: break
		e.h = h
		if e.i < n * n: return
		var f := PackedVector3Array()
		for z in n - 1: for x in n - 1:
			var a := h[z * n + x]; var b := h[z * n + x + 1]; var d := h[(z + 1) * n + x]; var g := h[(z + 1) * n + x + 1]
			if minf(minf(a, b), minf(d, g)) < -0.5: continue # lac
			var A := Vector3(ox + x * PAS, a, oz + z * PAS); var B := Vector3(ox + (x + 1) * PAS, b, oz + z * PAS); var D := Vector3(ox + x * PAS, d, oz + (z + 1) * PAS); var G := Vector3(ox + (x + 1) * PAS, g, oz + (z + 1) * PAS)
			f.append_array([A, B, D, B, G, D])
		if not f.is_empty(): e.src.add_faces(f, Transform3D.IDENTITY)
		return
	if e.f < 0: # 2. corps présents dans la tuile
		e.f = 0; etape_nom = "corps"
		if e.min > e.max: _finir(c, null); return
		var q := PhysicsShapeQueryParameters3D.new(); var bo := BoxShape3D.new(); bo.size = Vector3(TUILE + 2 * MARGE, e.max - e.min + 12.0, TUILE + 2 * MARGE)
		q.shape = bo; q.collision_mask = 1; q.transform.origin = Vector3(ox + bo.size.x / 2, (e.max + e.min) / 2 + 3.0, oz + bo.size.z / 2)
		e.formes = esp.intersect_shape(q, 1024); return
	while e.f < e.formes.size():
		etape_nom = "forme %d" % PhysicsServer3D.shape_get_type(PhysicsServer3D.body_get_shape(e.formes[e.f].rid, e.formes[e.f].shape))
		_ajouter(e.src, e.formes[e.f]); e.f += 1
		if Time.get_ticks_usec() - t0 > BUDGET_US: return
	# 3. cuisson sur un autre fil
	var m := NavigationMesh.new(); m.cell_size = CELLULE; m.cell_height = CELLULE; m.agent_radius = 0.375; m.agent_height = 1.75; m.agent_max_climb = 0.5; m.agent_max_slope = 48.0
	m.region_min_size = 8.0; m.edge_max_error = 1.0; m.border_size = 1.0; m.detail_sample_distance = 3.0
	m.filter_baking_aabb = AABB(Vector3(c.x * TUILE - 1.0, e.min - 2.0, c.y * TUILE - 1.0), Vector3(TUILE + 2.0, e.max - e.min + 12.0, TUILE + 2.0))
	_etape = {}; etape_nom = "lancement"
	if _tache >= 0: WorkerThreadPool.wait_for_task_completion(_tache)
	_tache = WorkerThreadPool.add_task(_cuire.bind(m, e.src, c), false, "navigation des infectés")

func _cuire(m: NavigationMesh, src: NavigationMeshSourceGeometryData3D, c: Vector2i) -> void:
	NavigationServer3D.bake_from_source_geometry_data(m, src)
	_nettoyer(m)
	_finir.call_deferred(c, m)

## Retire les rares polygones dont un bord serait partagé par plus de deux voisins (Godot les refuse avec un avertissement).
func _nettoyer(m: NavigationMesh) -> void:
	var pts := m.get_vertices(); var vus := {}; var gardes: Array[PackedInt32Array] = []; var pas := Vector3(m.cell_size, m.cell_height, m.cell_size) * ECHELLE
	for i in m.get_polygon_count():
		var pol := m.get_polygon(i); var cles: Array = []; var bon := true
		for k in pol.size():
			var a := Vector3i((pts[pol[k]] / pas).floor()); var b := Vector3i((pts[pol[(k + 1) % pol.size()]] / pas).floor())
			var cle := [a, b] if a < b else [b, a]
			if int(vus.get(cle, 0)) + cles.count(cle) >= 2: bon = false
			cles.append(cle)
		if not bon: continue
		for cle: Array in cles: vus[cle] = int(vus.get(cle, 0)) + 1
		gardes.append(pol)
	if gardes.size() == m.get_polygon_count(): return
	retires += m.get_polygon_count() - gardes.size()
	m.clear_polygons()
	for pol in gardes: m.add_polygon(pol)

func _finir(c: Vector2i, m: NavigationMesh) -> void:
	_etape = {}; _en_cours = false; cuites += 1
	if not is_inside_tree() or not is_instance_valid(monde): return
	if maxi(absi(c.x - _centre.x), absi(c.y - _centre.y)) > RAYON + 1: return # le joueur est déjà loin
	if regions.has(c): NavigationServer3D.free_rid(regions[c])
	var r := NavigationServer3D.region_create()
	NavigationServer3D.region_set_map(r, monde.get_world_3d().navigation_map)
	if m: NavigationServer3D.region_set_navigation_mesh(r, m)
	regions[c] = r; tuile_prete.emit(c)

func _ajouter(src: NavigationMeshSourceGeometryData3D, r: Dictionary) -> void:
	var rid: RID = r.rid; var i: int = r.shape
	if i >= PhysicsServer3D.body_get_shape_count(rid): return
	var f := PhysicsServer3D.body_get_shape(rid, i)
	var t: Transform3D = PhysicsServer3D.body_get_state(rid, PhysicsServer3D.BODY_STATE_TRANSFORM) * PhysicsServer3D.body_get_shape_transform(rid, i)
	var genre := PhysicsServer3D.shape_get_type(f)
	if genre == PhysicsServer3D.SHAPE_HEIGHTMAP: return # terrain : déjà relevé
	if _faces.has(f):
		if not (_faces[f] as PackedVector3Array).is_empty(): src.add_faces(_faces[f], t)
		return
	var d: Variant = PhysicsServer3D.shape_get_data(f); var ray := 0.0; var h := 0.0
	match genre:
		PhysicsServer3D.SHAPE_CYLINDER, PhysicsServer3D.SHAPE_CAPSULE: ray = d.radius; h = d.height
		PhysicsServer3D.SHAPE_SPHERE: ray = d; h = d * 2.0
		PhysicsServer3D.SHAPE_BOX:
			if not _faces.has(f):
				var b := BoxMesh.new(); b.size = d * 2.0; _faces[f] = b.get_faces()
		PhysicsServer3D.SHAPE_CONVEX_POLYGON:
			if not _faces.has(f):
				var cv := ConvexPolygonShape3D.new(); cv.points = d; _faces[f] = cv.get_debug_mesh().get_faces() if cv.points.size() > 3 else PackedVector3Array()
				if (_faces[f] as PackedVector3Array).is_empty() and cv.points.size() > 3: _faces[f] = _boite(cv.points)
		PhysicsServer3D.SHAPE_CONCAVE_POLYGON:
			if not _faces.has(f):
				var fa: PackedVector3Array = d.faces; var bb := AABB(fa[0], Vector3.ZERO) if fa.size() else AABB()
				for k in range(0, fa.size(), 7): bb = bb.expand(fa[k])
				_faces[f] = PackedVector3Array() if monde.has_method("hauteur") and maxf(bb.size.x, bb.size.z) > 60.0 else fa # très grand : c'est le terrain
		_: return
	if ray > 0.0: # troncs et poteaux : simple découpe au sol, très économique
		var up := t.basis.y.normalized()
		if absf(up.y) > 0.6:
			var l := PackedVector3Array(); var k := ray * t.basis.x.length() + 0.35
			for a in 8: l.append(Vector3(t.origin.x + cos(-a * TAU / 8) * k, 0, t.origin.z + sin(-a * TAU / 8) * k))
			src.add_projected_obstruction(l, t.origin.y - h * 0.5 - 0.5, h + 1.0, true); return
		var b := BoxMesh.new(); b.size = Vector3(ray * 1.7, h, ray * 1.7); src.add_faces(b.get_faces(), t); return
	var fs: PackedVector3Array = _faces.get(f, PackedVector3Array())
	if not fs.is_empty(): src.add_faces(fs, t)

func _boite(pts: PackedVector3Array) -> PackedVector3Array:
	var bb := AABB(pts[0], Vector3.ZERO)
	for p in pts: bb = bb.expand(p)
	var b := BoxMesh.new(); b.size = bb.size; var f := b.get_faces()
	for i in f.size(): f[i] += bb.get_center()
	return f

func _exit_tree() -> void:
	if _tache >= 0: WorkerThreadPool.wait_for_task_completion(_tache); _tache = -1
	for r: RID in regions.values(): NavigationServer3D.free_rid(r)
	regions.clear()
