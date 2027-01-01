extends SceneTree
## Ajoute des niveaux de détail aux modèles de cuit/ (sous-bois et falaises). À relancer après cuire.gd :
## ../godot --headless --path . -s res://monde/outils/niveaux.gd
func _init() -> void:
	var l: Array = ["res://monde/cuit/rock_face_01_0.res"]
	for n: String in MondeVegetation.SOUS: for v: int in MondeVegetation.SOUS[n][0]: l.append("res://monde/cuit/%s_%d.res" % [n, v])
	for f: String in l:
		var m: ArrayMesh = ResourceLoader.load(f, "", ResourceLoader.CACHE_MODE_IGNORE); var i := ImporterMesh.new()
		for s in m.get_surface_count(): i.add_surface(Mesh.PRIMITIVE_TRIANGLES, m.surface_get_arrays(s), [], {}, m.surface_get_material(s), "", 0)
		i.generate_lods(60.0, 0.0, []); var t := []
		for k in i.get_surface_lod_count(0): t.append([snappedf(i.get_surface_lod_size(0, k), 0.001), i.get_surface_lod_indices(0, k).size() / 3])
		print(f.get_file(), " ", m.surface_get_array_index_len(0) / 3, " ", t); ResourceSaver.save(i.get_mesh(), f, ResourceSaver.FLAG_COMPRESS)
	quit()
