class_name CasseObjet
extends StaticBody3D
## Objet posé cassable. Petit : il éclate d'un coup. Gros : il passe en morceaux, chacun avec sa résistance, et ce qui n'est plus porté tombe.
## Ce script est posé sur le corps d'origine par CasseObjets.armer().

var casse: Casse
var regle: Dictionary                 ## ligne de CasseObjets.REGLES
var lot: Dictionary                   ## maillages, formes et voisins partagés entre objets identiques (même modèle, même échelle)
var vue: Node3D                       ## modèle intact
var mats: Array = []                  ## matières affichées, par morceau puis par surface
var pv := PackedFloat32Array()        ## une case par morceau (gros) ou une seule (petit)
var portes: Array[CasseObjet] = []    ## objets empilés sur celui-ci
var bornes := AABB()                  ## boîte dans le repère du corps
var calques := 1; var portee := 0.0
var morceaux: Array[MeshInstance3D] = []; var formes := PackedInt32Array()
var detaille := false; var fini := false; var ouvert := 0
var _file := []; var _appui := false

func preparer(c: Casse, r: Dictionary, l: Dictionary, v: Node3D) -> void:
	casse = c; regle = r; lot = l; vue = v; bornes = l.bornes; pv.resize(l.mailles.size() if r.gros else 1); pv.fill(r.pv)

func vivant(i: int) -> bool: return pv[i] > 0.0
func centre() -> Vector3: return global_transform * bornes.get_center()

# ------------------------------------------------------------------ coups
func toucher(degats: float, point: Vector3, direction: Vector3, _os: String = "", force: float = 0.0) -> void:
	if fini: return
	blesser(_morceau(to_local(point)) if regle.gros else 0, degats * float(regle.crosse if force >= 40.0 else regle.balle), direction * (2.2 if force >= 40.0 else 1.3), point)

func blesser(i: int, d: float, v: Vector3, p: Vector3) -> void:
	if i < 0 or d <= 0.0 or pv[i] <= 0.0: return
	pv[i] -= d
	if pv[i] <= 0.0: _file.append([i, v, p]); pv[i] = 0.0
	elif regle.gros and regle.fend and pv[i] < regle.pv * 0.5 and not (detaille and morceaux[i].has_meta("fend")): _file.append([i, Vector3.ZERO, p])
	else: return
	casse.reveiller(self)

func souffle(p: Vector3, rayon: float, force: float) -> void:
	if fini: return
	var c := centre(); var d := c.distance_to(p)
	if d > rayon + bornes.size.length() * 0.5: return
	var k := 1.0
	if d > 0.6:
		var q := PhysicsRayQueryParameters3D.create(p + Vector3.UP * 0.4, c, 1, [get_rid()]); var h := get_world_3d().direct_space_state.intersect_ray(q)
		if not h.is_empty() and h.collider is CasseMur: k = 0.3
	for i in pv.size():
		var w: Vector3 = global_transform * (lot.centres[i] as Vector3) if regle.gros else c; var v := w - p; var f := 1.0 - v.length() / rayon
		if f > 0.0: blesser(i, force * f * k, (v.normalized() + Vector3.UP * 0.45) * (2.0 + 7.0 * f), w)

func bruler(p: Vector3, rayon: float, degats: float) -> void:
	if fini or regle.feu <= 0.0: return
	var q := to_local(p)
	if bornes.grow(rayon).has_point(q):
		for i in pv.size():
			var b: AABB = lot.boites[i] if regle.gros else bornes; var n := q.clamp(b.position, b.end)
			if n.distance_to(q) < rayon: blesser(i, degats * regle.feu, Vector3.UP * 0.3, global_transform * (b.get_center()))

## morceau le plus proche d'un point du repère du corps
func _morceau(q: Vector3) -> int:
	var m := -1; var md := 1e9
	for i in pv.size():
		if pv[i] <= 0.0: continue
		var b: AABB = lot.boites[i]; var d := q.clamp(b.position, b.end).distance_to(q)
		if d > 0.3 or d > md + 0.02: continue
		var e := 1e9; var pts: PackedVector3Array = lot.points[i]; var o: Vector3 = q - lot.centres[i]
		for x in pts: e = minf(e, x.distance_squared_to(o))
		d += sqrt(e) * 0.5 + o.length() * 0.25
		if d < md: md = d; m = i
	return m

# ------------------------------------------------------------------ rupture (par petits budgets, appelé par Casse)
func travailler(t0: int, budget: int) -> bool:
	while not _file.is_empty():
		var x: Array = _file.pop_front()
		if regle.gros:
			if pv[x[0]] > 0.0: _fendre(x[0])
			else: _detacher(x[0], x[1], x[2])
		else: _eclater(x[1], x[2])
		if Time.get_ticks_usec() - t0 > budget: return false
	if _appui: _appui = false; _tenir()
	if ouvert > 0 and not fini and ouvert >= pv.size(): _clore()
	return _file.is_empty() and not _appui

func _masse(i: int) -> float: return regle.masse * float(lot.parts[i])

func _lancer(i: int, v: Vector3) -> RigidBody3D:
	var r := casse.debris(lot.mailles[i], global_transform * Transform3D(Basis(), lot.centres[i]), v, _masse(i), regle.matiere, Vector3.ZERO, lot.reduites[i], mats[i], lot.base)
	if r and regle.gros: r.add_collision_exception_with(self)
	return r

func _eclater(v: Vector3, p: Vector3) -> void:
	if fini: return
	fini = true; var c := bornes.get_center()
	for i in lot.mailles.size():
		if i == 9: break
		_lancer(i, v * 0.8 + global_basis * ((lot.centres[i] as Vector3) - c).normalized() * (1.4 + v.length() * 0.35) + Vector3.UP * 0.6)
	_disparaitre(); casse.rompu(p, regle.matiere, regle.ampleur); _lacher()

## plus rien à toucher : les balles, le joueur et les infectés passent
func _disparaitre() -> void:
	fini = true; collision_layer = 0; vue.visible = false
	for n in get_children():
		if n is CollisionShape3D: n.set_deferred("disabled", true)
		elif n is Decal: n.visible = false

func _clore() -> void: _disparaitre(); _lacher()

func _detailler() -> void:
	if detaille: return
	detaille = true; vue.visible = false
	for n in get_children(): if n is CollisionShape3D: n.disabled = true
	for i in lot.mailles.size():
		var e := MeshInstance3D.new(); e.mesh = lot.mailles[i]; e.transform = Transform3D(lot.base, lot.centres[i]); e.layers = calques; e.visibility_range_end = portee; e.gi_mode = GeometryInstance3D.GI_MODE_DISABLED
		for s in mats[i].size(): e.set_surface_override_material(s, mats[i][s])
		add_child(e); morceaux.append(e)
		var w := create_shape_owner(self); shape_owner_add_shape(w, lot.formes[i]); shape_owner_set_transform(w, Transform3D(Basis(), lot.centres[i])); formes.append(w)

## à mi-résistance le morceau joue dans son logement : la fissure se voit
func _fendre(i: int) -> void:
	_detailler(); var e := morceaux[i]
	if e == null or e.has_meta("fend"): return
	e.set_meta("fend", true); var a := Vector3(_h(i, 1), _h(i, 2), _h(i, 3)).normalized()
	e.transform = Transform3D(Basis(a, regle.fend) * (lot.base as Basis), (lot.centres[i] as Vector3) + a * regle.fend * 0.35)
	casse.bruit(regle.matiere, e.global_position, -6.0)

func _h(i: int, s: int) -> float: return fposmod(sin(i * 12.9898 + s * 78.233) * 43758.5453, 1.0) - 0.5

func _oter(i: int) -> void:
	_detailler(); pv[i] = 0.0; ouvert += 1; remove_shape_owner(formes[i]); morceaux[i].queue_free(); morceaux[i] = null; _appui = true
	var b: AABB = (lot.boites[i] as AABB).grow(0.04)
	for n in get_children(): if n is Decal and b.has_point(n.position): n.visible = false

func _detacher(i: int, v: Vector3, p: Vector3) -> void:
	if detaille and morceaux[i] == null: return
	_oter(i); _lancer(i, v + global_basis * ((lot.centres[i] as Vector3) - bornes.get_center()).normalized() * 0.6); casse.rompu(p, regle.matiere, regle.ampleur)
	if regle.has("cables") and CasseObjets.cables: CasseObjets.cables.couper(self)

## morceaux encore reliés au sol de proche en proche ; les autres tombent
func _tenir() -> void:
	var vu := {}; var f: Array[int] = []; var s := AABB(); var nb := 0
	for i: int in lot.sol: if pv[i] > 0.0: f.append(i); vu[i] = true; s = (lot.boites[i] as AABB) if nb == 0 else s.merge(lot.boites[i]); nb += 1
	var g := Vector3.ZERO; var mt := 0.0; var t := 0
	while t < f.size():
		var i := f[t]; t += 1; var k := _masse(i); g += (lot.centres[i] as Vector3) * k; mt += k
		for j: int in lot.voisins[i]: if pv[j] > 0.0 and not vu.has(j): vu[j] = true; f.append(j)
	if nb > 0: # le tas restant bascule si son poids sort de ses appuis
		g /= mt; s = s.grow(0.12 + bornes.size.length() * 0.04)
		if g.x < s.position.x or g.x > s.end.x or g.z < s.position.z or g.z > s.end.z: vu.clear()
	var l: Array[int] = []
	for i in pv.size(): if pv[i] > 0.0 and not vu.has(i): l.append(i)
	if l.is_empty(): return
	if regle.has("bloc"): _basculer(l); return
	for i in l: pv[i] = 0.0; _file.append([i, Vector3(0, -0.3, 0), global_transform * (lot.centres[i] as Vector3)])

## le haut d'un poteau tombe d'une seule pièce
func _basculer(l: Array[int]) -> void:
	var r := _lancer(l[0], Vector3.ZERO); var o: Vector3 = lot.centres[l[0]]; var mt := 0.0
	for i in l:
		mt += _masse(i); _oter(i)
		if r == null or i == l[0]: continue
		var e := MeshInstance3D.new(); e.mesh = lot.mailles[i]; e.transform = Transform3D(lot.base, (lot.centres[i] as Vector3) - o); e.visibility_range_end = 120.0
		for s in mats[i].size(): e.set_surface_override_material(s, mats[i][s])
		r.add_child(e); var c := CollisionShape3D.new(); c.shape = lot.reduites[i]; c.position = (lot.centres[i] as Vector3) - o; r.add_child(c)
	if r: r.mass = mt; r.angular_damp = 0.15; r.linear_velocity = Vector3(0, -0.2, 0); r.angular_velocity = Vector3(randf_range(-1, 1), 0, randf_range(-1, 1)).normalized() * 0.45; casse.bruit("bois", r.global_position, 4.0)

# ------------------------------------------------------------------ objets empilés
func _lacher() -> void:
	if portes.is_empty(): return
	await get_tree().physics_frame
	await get_tree().physics_frame
	for o in portes: if is_instance_valid(o) and not o.fini: o.retomber(casse._restaure)

func retomber(direct := false) -> void:
	var q := PhysicsRayQueryParameters3D.create(global_position + Vector3.UP * 0.1, global_position + Vector3.DOWN * 12.0, 1, [get_rid()]); var h := get_world_3d().direct_space_state.intersect_ray(q)
	if h.is_empty(): return
	var d: float = global_position.y - h.position.y
	if d < 0.03: return
	if direct: global_position.y = h.position.y; return
	var w := create_tween(); w.tween_property(self, "global_position:y", h.position.y, sqrt(2.0 * d / 9.8)).set_ease(Tween.EASE_IN).set_trans(Tween.TRANS_QUAD); w.tween_callback(func() -> void: casse.bruit(regle.matiere, global_position, -2.0))

# ------------------------------------------------------------------ partie enregistrée
func etat_casse() -> Variant:
	if fini: return {"f": 1}
	var r := []; var a := {}
	for i in pv.size():
		if pv[i] <= 0.0: r.append(i)
		elif pv[i] < regle.pv: a[str(i)] = snappedf(pv[i], 0.1)
	if r.is_empty() and a.is_empty(): return null
	return {"r": r, "a": a}

func restaurer(e: Variant) -> void:
	if not e is Dictionary or fini: return
	if e.has("f"): pv.fill(0.0); _clore(); return
	for i: Variant in e.get("r", []): if int(i) < pv.size(): _oter(int(i))
	for k: String in e.get("a", {}):
		var i := int(k)
		if i < pv.size(): pv[i] = float(e.a[k]); if regle.gros and regle.fend and pv[i] < regle.pv * 0.5: _fendre(i)
	_appui = false; _file.clear()
	if regle.has("cables") and ouvert > 0 and CasseObjets.cables: CasseObjets.cables.couper(self)
