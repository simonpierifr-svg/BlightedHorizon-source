class_name CasseFenetre
extends StaticBody3D
## Une matière d'un encadrement (verre, menuiserie, pierre, zinc) : se touche et cède seule. L'encadrement tombe aussi quand le mur qui le tient disparaît.
const PV := {"verre": 6.0, "cadre": 70.0, "pierre": 420.0, "metal": 110.0}
var casse: Casse; var genre := "pierre"; var pv := 50.0; var vue: MeshInstance3D; var murs: Array = []; var vive := true

static func monter(o: Node3D, mats: Dictionary, h: Node3D) -> void:
	for mi: MeshInstance3D in o.find_children("*", "MeshInstance3D", true, false):
		var t := Transform3D(); var n: Node = mi
		while n != h: t = (n as Node3D).transform * t; n = n.get_parent()
		for s in mi.mesh.get_surface_count():
			var nm := mi.mesh.surface_get_material(s).resource_name; var f := CasseFenetre.new(); f.genre = nm if PV.has(nm) else "pierre"; f.pv = PV[f.genre]; f.set_meta("matiere", {"cadre": "bois"}.get(f.genre, f.genre)); f.collision_layer = 512; f.collision_mask = 0
			var m := ArrayMesh.new(); m.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, mi.mesh.surface_get_arrays(s)); m.surface_set_material(0, mats.get(nm, mats["pierre"])); f.vue = MeshInstance3D.new(); f.vue.mesh = m; f.vue.visibility_range_end = 120.0; f.add_child(f.vue)
			var c := CollisionShape3D.new(); c.shape = m.create_trimesh_shape(); f.add_child(c); f.transform = t; h.add_child(f)
	o.queue_free()

func lier() -> void:
	set_meta("cle", "f%d_%d_%d_%s" % [roundi(position.x * 10), roundi(position.y * 10), roundi(position.z * 10), genre]); var b := (transform * vue.mesh.get_aabb()).grow(0.12)
	for m: Node in get_parent().get_children():
		if not m is CasseMur: continue
		for j in m.nr: for i in m.nc: if m.la(i, j) and b.has_point(m.centre(i, j)): murs.append([m, i, j])
	casse.appuis_changes.connect(_appui)

func _appui() -> void:
	if not vive or murs.is_empty(): return
	var n := 0
	for m: Array in murs: if m[0].la(m[1], m[2]): n += 1
	if n < murs.size() * 0.6: _rompre(Vector3(0, -0.5, 0))

func toucher(degats: float, _p: Vector3, d: Vector3, _os := "", _f := 0.0) -> void:
	pv -= degats; if pv <= 0.0: _rompre(d * clampf(degats * 0.08, 1.0, 5.0))
func souffle(p: Vector3, rayon: float, force: float) -> void:
	var d := (global_transform * vue.mesh.get_aabb()).get_center().distance_to(p); if vive and d < rayon * (1.8 if genre == "verre" else 1.0): toucher(force * pow(maxf(0.05, 1.0 - d / rayon), 1.5), p, (global_position - p).normalized())
func bruler(p: Vector3, rayon: float, degats: float) -> void: if vive and genre == "cadre" and global_position.distance_to(p) < rayon + 0.6: toucher(degats, p, Vector3.ZERO)

func _eteindre() -> void: vive = false; vue.hide(); collision_layer = 0
func _rompre(elan: Vector3) -> void:
	if not vive: return
	_eteindre(); if casse == null: return
	var b := vue.mesh.get_aabb(); var mat := vue.mesh.surface_get_material(0); var g := global_transform; var mat_d := str(get_meta("matiere")); var f: PackedVector3Array = vue.mesh.get_faces(); if f.is_empty(): return
	for k in {"verre": 16, "cadre": 9, "pierre": 9, "metal": 4}[genre]: # les éclats partent de la matière elle-même
		var q := randi_range(0, f.size() / 3 - 1) * 3; var c := (f[q] + f[q + 1] + f[q + 2]) / 3.0; var m := MondeMaille.new(); m.al.randomize(); var s := Vector3.ONE
		match genre:
			"verre":
				var l := randf_range(0.05, 0.16); var a := Vector3(0, l, 0); var e := Vector3(-l * randf_range(0.3, 0.7), -l * 0.4, 0); var h := Vector3(l * randf_range(0.2, 0.8), -l * 0.6, 0); var z := Vector3(0, 0, 0.002); m.quad(a + z, h + z, e + z, a + z); m.quad(a - z, e - z, h - z, a - z); s = Vector3(l, l * 1.6, 0.01)
			"cadre": casse.debris((casse.parts.filter(func(x: Node) -> bool: return x is CasseStructure)[0] as CasseStructure).troncon(Vector3(0.045, 0.04, randf_range(0.15, 0.45)), true, true, mat), g * Transform3D(Basis.from_euler(Vector3(randf() * TAU, randf() * TAU, 0)), c), elan * randf_range(0.4, 1.0), 0.5, "bois", Vector3(0.045, 0.04, 0.3)); continue
			"pierre": s = Vector3(randf_range(0.1, 0.22), randf_range(0.08, 0.16), randf_range(0.1, 0.2)); m.boite(Transform3D(), s)
			"metal": s = Vector3(0.1, minf(b.size.y, 0.5), 0.1); m.boite(Transform3D(), s)
		casse.debris(m.maillage(casse.interieur("pierre") if genre == "pierre" else mat), g * Transform3D(Basis.from_euler(Vector3(randf(), randf() * TAU, randf())), c), elan * randf_range(0.4, 1.0), maxf(0.2, s.x * s.y * s.z * 2300.0), mat_d, s)
	casse.rompu(g * b.get_center(), mat_d, 1.0)

func etat_casse() -> Variant: return null if vive else 1
func restaurer(_e: Variant) -> void: _eteindre()
