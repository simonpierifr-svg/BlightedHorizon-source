extends SceneTree
## Outil hors jeu : prépare monde/cuit/ (versions allégées, variantes séparées, panneaux lointains).
## /home/user/godot/photo.sh -s res://monde/outils/cuire.gd
const ARBRES: Array[String] = ["sapin_a", "sapin_b", "sapin_c", "sapin_haut", "sapin_jeune", "epicea", "pin_sylvestre", "bouleau_a", "bouleau_b", "arbre_mort_a", "pin_mort"]
## nom : [séparer, triangles visés par variante (0 = tout garder)]
const DIVERS := {"fern_02": [true, 0], "grass_medium_02": [true, 0], "rock_moss_set_01": [true, 0], "shrub_04": [true, 1400], "dandelion_01": [true, 700], "ortie": [false, 1600], "root_cluster_01": [false, 4000], "dead_tree_trunk_02": [false, 5000], "sf_tronc_tombe": [false, 0], "tree_stump_01": [false, 3500], "tree_stump_02": [false, 3500], "boulder_01": [false, 5000], "namaqualand_boulder_02": [false, 0], "rock_face_01": [false, 7000], "coastal_cliff_01": [false, 0]}
var fiche := {}

func maillage(nom: String) -> Array:
	var o: Node3D = load("res://import/%s/%s.gltf" % [nom, nom]).instantiate()
	var m: MeshInstance3D = o.find_children("*", "MeshInstance3D", true, false)[0]
	var t := Transform3D(); var n: Node = m
	while n is Node3D: t = n.transform * t; n = n.get_parent()
	return [m.mesh, t]

func racines(idx: PackedInt32Array, pos: PackedVector3Array) -> PackedInt32Array:
	var p := PackedInt32Array(); p.resize(pos.size())
	for i in pos.size(): p[i] = i
	var vus := {}
	for i in pos.size():
		var c := Vector3i(pos[i] * 20000.0)
		if vus.has(c): p[i] = vus[c]
		else: vus[c] = i
	for t in range(0, idx.size(), 3):
		for k in [1, 2]:
			var a := idx[t]; var b := idx[t + k]
			while p[a] != a: p[a] = p[p[a]]; a = p[a]
			while p[b] != b: p[b] = p[p[b]]; b = p[b]
			if a != b: p[b] = a
	for i in pos.size():
		var a := i
		while p[a] != a: a = p[a]
		p[i] = a
	return p

func compacter(a: Array, idx: PackedInt32Array, pos: PackedVector3Array) -> Array:
	var carte := {}; var ordre := PackedInt32Array(); var ni := PackedInt32Array()
	for i in idx:
		if not carte.has(i): carte[i] = ordre.size(); ordre.append(i)
		ni.append(carte[i])
	var r := []; r.resize(Mesh.ARRAY_MAX)
	var P := PackedVector3Array(); var N := PackedVector3Array(); var U := PackedVector2Array(); var T := PackedFloat32Array()
	for i in ordre:
		P.append(pos[i]); N.append(a[Mesh.ARRAY_NORMAL][i]); U.append(a[Mesh.ARRAY_TEX_UV][i])
		if a[Mesh.ARRAY_TANGENT]: for k in 4: T.append(a[Mesh.ARRAY_TANGENT][i * 4 + k])
	r[Mesh.ARRAY_VERTEX] = P; r[Mesh.ARRAY_NORMAL] = N; r[Mesh.ARRAY_TEX_UV] = U; r[Mesh.ARRAY_INDEX] = ni
	if T.size(): r[Mesh.ARRAY_TANGENT] = T
	return r

func reduire(a: Array, cible: int) -> PackedInt32Array:
	var s := SurfaceTool.new(); s.create_from_arrays(a)
	var r := s.generate_lod(0.4, cible * 3)
	return r if r.size() >= 30 else a[Mesh.ARRAY_INDEX]

func avec_lods(surfaces: Array, mats: Array) -> ArrayMesh:
	var im := ImporterMesh.new()
	for i in surfaces.size(): im.add_surface(Mesh.PRIMITIVE_TRIANGLES, surfaces[i], [], {}, mats[i])
	im.generate_lods(60.0, 25.0, [])
	var r: ArrayMesh = im.get_mesh()
	return r

func alleger(mesh: ArrayMesh, part_: float, grossi: float) -> ArrayMesh:
	var r := ArrayMesh.new()
	for s in mesh.get_surface_count():
		var a := mesh.surface_get_arrays(s); var pos: PackedVector3Array = a[Mesh.ARRAY_VERTEX]; var idx: PackedInt32Array = a[Mesh.ARRAY_INDEX]
		var mat := mesh.surface_get_material(s)
		if String(mat.resource_name) == "trunk":
			idx = reduire(a, maxi(260, idx.size() / 3 / 5))
		else:
			var rac := racines(idx, pos); var centre := {}; var nb := {}
			for i in pos.size(): centre[rac[i]] = centre.get(rac[i], Vector3()) + pos[i]; nb[rac[i]] = nb.get(rac[i], 0) + 1
			var garde := {}; var n := 0; var part := part_ if centre.size() > 300 else 0.75
			for c in centre:
				centre[c] /= nb[c]; n += 1
				if fposmod(n * 0.618034, 1.0) < part: garde[c] = true
			var k := lerpf(1.0, sqrt(1.0 / part), grossi)
			for i in pos.size(): pos[i] = centre[rac[i]] + (pos[i] - centre[rac[i]]) * k
			var ni := PackedInt32Array()
			for t in range(0, idx.size(), 3): if garde.has(rac[idx[t]]): ni.append_array(idx.slice(t, t + 3))
			idx = ni
		r.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, compacter(a, idx, pos)); r.surface_set_name(s, mat.resource_name)
	return r

func separer(nom: String, sep: bool, cible: int) -> void:
	var mt := maillage(nom); var mesh: ArrayMesh = mt[0]; var tr: Transform3D = mt[1]
	var a := mesh.surface_get_arrays(0); var pos: PackedVector3Array = a[Mesh.ARRAY_VERTEX]; var idx: PackedInt32Array = a[Mesh.ARRAY_INDEX]
	var nor: PackedVector3Array = a[Mesh.ARRAY_NORMAL]
	for i in pos.size(): pos[i] = tr * pos[i]; nor[i] = (tr.basis * nor[i]).normalized()
	a[Mesh.ARRAY_NORMAL] = nor; a[Mesh.ARRAY_VERTEX] = pos
	var groupes := []
	if sep:
		var rac := racines(idx, pos); var bas := {}
		# pied de chaque morceau (point le plus bas), puis regroupement par proximité au sol
		for i in pos.size():
			var c := rac[i]
			if not bas.has(c) or pos[i].y < bas[c].y: bas[c] = pos[i]
		var coupes: Array = {"fern_02": [0.48], "grass_medium_02": [0.11, 0.35, 0.61, 0.9], "shrub_04": [-0.178, -0.03, 0.167], "dandelion_01": [-3.5, -2.5, -1.5, -0.5]}.get(nom, [])
		var quoi := {}
		if coupes.size():
			for g in coupes.size() + 1: groupes.append(PackedInt32Array())
			for c in bas:
				var g := 0
				for x: float in coupes: if bas[c].x > x: g += 1
				quoi[c] = g
		else:
			for c in bas: quoi[c] = groupes.size(); groupes.append(PackedInt32Array())
		for t in range(0, idx.size(), 3): groupes[quoi[rac[idx[t]]]].append_array(idx.slice(t, t + 3))
	else: groupes = [idx]
	var n := 0; fiche[nom] = []
	for g: PackedInt32Array in groupes:
		if g.size() < 90: continue
		var bb := AABB(pos[g[0]], Vector3())
		for i in g: bb = bb.expand(pos[i])
		var q := pos.duplicate(); var dec := Vector3(); var nb := 0
		for i in g: if pos[i].y < bb.position.y + bb.size.y * 0.15: dec += pos[i]; nb += 1
		dec /= nb; dec.y = 0.0
		if not sep: dec = bb.get_center(); dec.y = 0.0
		for i in q.size(): q[i] -= dec
		var c := compacter(a, g, q)
		if cible > 0: c = compacter(c, reduire(c, cible), c[Mesh.ARRAY_VERTEX])
		var am := avec_lods([c], [null]); ResourceSaver.save(am, "res://monde/cuit/%s_%d.res" % [nom, n], ResourceSaver.FLAG_COMPRESS)
		print(nom, " ", n, " tri ", c[Mesh.ARRAY_INDEX].size() / 3, " boite ", am.get_aabb()); n += 1
		fiche[nom].append(c[Mesh.ARRAY_INDEX].size() / 3)

func panneau(mesh: ArrayMesh, normales: bool, angle: float) -> Image:
	var v := SubViewport.new(); v.size = Vector2i(256, 512) * 2; v.transparent_bg = true; v.own_world_3d = true; v.render_target_update_mode = SubViewport.UPDATE_ALWAYS; v.use_taa = false
	root.add_child(v)
	var e := WorldEnvironment.new(); e.environment = Environment.new(); e.environment.background_mode = Environment.BG_CLEAR_COLOR; e.environment.ambient_light_source = Environment.AMBIENT_SOURCE_DISABLED; v.add_child(e)
	var bb := mesh.get_aabb(); var m := MeshInstance3D.new(); m.mesh = mesh; m.rotation.y = angle; m.lod_bias = 100.0; v.add_child(m)
	for s in mesh.get_surface_count():
		var o: BaseMaterial3D = mesh.surface_get_material(s); var sh := ShaderMaterial.new(); sh.shader = Shader.new()
		sh.shader.code = "shader_type spatial; render_mode unshaded, cull_disabled; uniform sampler2D t : source_color; uniform float c; varying vec3 q; void vertex(){ q = VERTEX; } void fragment(){ vec4 x = texture(t, UV); if (x.a < c) discard; ALBEDO = %s; }" % ("pow((normalize(mix(NORMAL, normalize((VIEW_MATRIX * MODEL_MATRIX * vec4(q - vec3(0.0, %f, 0.0), 0.0)).xyz), %f)) * 0.5 + 0.5), vec3(2.2))" % [bb.size.y * 0.42, 0.65 if s > 0 else 0.0] if normales else "x.rgb")
		sh.set_shader_parameter("t", o.albedo_texture); sh.set_shader_parameter("c", 0.35 if s > 0 else -1.0); m.set_surface_override_material(s, sh)
	var c := Camera3D.new(); c.projection = Camera3D.PROJECTION_ORTHOGONAL; c.size = bb.size.y; c.position = Vector3(0, bb.size.y * 0.5, 40); v.add_child(c); c.current = true
	for i in 3: await process_frame
	await RenderingServer.frame_post_draw
	var im := v.get_texture().get_image(); im.convert(Image.FORMAT_RGBA8); v.queue_free()
	return im

func _init() -> void:
	await process_frame
	for f in DirAccess.get_files_at("res://monde/cuit"): if f.ends_with(".res") and f != "relief.res": DirAccess.remove_absolute(ProjectSettings.globalize_path("res://monde/cuit/" + f))
	for n in DIVERS: separer(n, DIVERS[n][0], DIVERS[n][1])
	var A := Image.create_empty(256 * ARBRES.size() * 2, 512, false, Image.FORMAT_RGBA8); var N := A.duplicate()
	fiche["arbres"] = {}
	for i in ARBRES.size():
		var mesh: ArrayMesh = maillage(ARBRES[i])[0]; var l := alleger(mesh, 0.55, 0.45)          # vue : cartes presque à leur taille, sinon la couronne devient une masse
		ResourceSaver.save(alleger(mesh, 0.34, 0.85), "res://monde/cuit/%s_ombre.res" % ARBRES[i], ResourceSaver.FLAG_COMPRESS)
		ResourceSaver.save(l, "res://monde/cuit/%s_leger.res" % ARBRES[i], ResourceSaver.FLAG_COMPRESS)
		var t := 0
		for s in l.get_surface_count(): t += l.surface_get_array_index_len(s) / 3
		print(ARBRES[i], " leger ", t); var h := mesh.get_aabb().size.y; fiche["arbres"][ARBRES[i]] = [h, t]
		for k in 2:
			var a := await panneau(mesh, false, k * PI / 2); var b := await panneau(mesh, true, k * PI / 2)
			a.fix_alpha_edges(); b.fix_alpha_edges()
			a.resize(256, 512, Image.INTERPOLATE_TRILINEAR if false else Image.INTERPOLATE_BILINEAR); b.resize(256, 512, Image.INTERPOLATE_BILINEAR)
			A.blit_rect(a, Rect2i(0, 0, 256, 512), Vector2i((i * 2 + k) * 256, 0)); N.blit_rect(b, Rect2i(0, 0, 256, 512), Vector2i((i * 2 + k) * 256, 0))
	A.save_png("res://monde/textures/panneaux_a.png"); N.save_png("res://monde/textures/panneaux_n.png")
	var f := FileAccess.open("res://monde/cuit/fiche.json", FileAccess.WRITE); f.store_string(JSON.stringify(fiche)); f.close()
	quit()
