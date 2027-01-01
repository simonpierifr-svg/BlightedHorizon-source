# Outil : découpe les armes importées en pièces mobiles et les enregistre dans joueur/modeles/.
# godot --headless --path . -s res://joueur/construire.gd
extends SceneTree

func _init() -> void:
	DirAccess.make_dir_recursive_absolute("res://joueur/modeles")
	var charg := func(m: String, _p: Vector3, _l: Vector2) -> bool: return m.contains("chargeur")
	var levier := func(m: String, p: Vector3, _l: Vector2) -> bool: return not m.contains("chargeur") and p.x > 0.0205 and p.z > -0.04 and p.z < 0.012 and p.y > 0.078 and p.y < 0.106
	decoupe("fusil_assaut", Transform3D.IDENTITY, {"chargeur": charg, "levier": levier})
	var r := Transform3D(Basis(Vector3.UP, PI / 2.0), Vector3.ZERO)
	decoupe("pistolet", r, {"culasse": func(_m: String, p: Vector3, l: Vector2) -> bool: return p.y > 0.0325 and l.x > -0.0465})
	r = Transform3D(Basis(Vector3.UP, PI).scaled(Vector3.ONE / 9.4), Vector3.ZERO)
	decoupe("fusil_pompe", r, {"canons": func(_m: String, p: Vector3, l: Vector2) -> bool: return (p.z < -0.042 and l.y < -0.03) or l.x < -0.09})
	quit()

func decoupe(nom: String, tr: Transform3D, regles: Dictionary) -> void:
	var sc: Node3D = (load("res://import/%s/%s.gltf" % [nom, nom]) as PackedScene).instantiate()
	var pieces: Dictionary = {}
	for mi: MeshInstance3D in sc.find_children("*", "MeshInstance3D", true, false):
		for s in mi.mesh.get_surface_count():
			var a := mi.mesh.surface_get_arrays(s)
			var mat := mi.mesh.surface_get_material(s)
			var v: PackedVector3Array = a[Mesh.ARRAY_VERTEX]; var n: PackedVector3Array = a[Mesh.ARRAY_NORMAL]; var u: PackedVector2Array = a[Mesh.ARRAY_TEX_UV]; var ix: PackedInt32Array = a[Mesh.ARRAY_INDEX]
			var tri: Dictionary = {}
			for t in range(0, ix.size(), 3):
				var c := tr * ((v[ix[t]] + v[ix[t + 1]] + v[ix[t + 2]]) / 3.0)
				var z0 := (tr * v[ix[t]]).z; var z1 := (tr * v[ix[t + 1]]).z; var z2 := (tr * v[ix[t + 2]]).z; var l := Vector2(minf(z0, minf(z1, z2)), maxf(z0, maxf(z1, z2)))
				var ou := "corps"
				for k: String in regles:
					if regles[k].call(mat.resource_name, c, l): ou = k; break
				if not tri.has(ou): tri[ou] = PackedInt32Array()
				tri[ou].append_array([ix[t], ix[t + 1], ix[t + 2]])
			for ou: String in tri:
				var st := SurfaceTool.new(); st.begin(Mesh.PRIMITIVE_TRIANGLES)
				var vus: Dictionary = {}
				for i: int in tri[ou]:
					if not vus.has(i):
						vus[i] = vus.size(); st.set_normal((tr.basis * n[i]).normalized()); st.set_uv(u[i]); st.add_vertex(tr * v[i])
					st.add_index(vus[i])
				st.generate_tangents(); st.set_material(mat)
				if not pieces.has(ou): pieces[ou] = ArrayMesh.new()
				st.commit(pieces[ou])
	for ou: String in pieces:
		var f := "res://joueur/modeles/%s_%s.res" % [nom, ou]
		print(f, " ", ResourceSaver.save(pieces[ou], f, ResourceSaver.FLAG_COMPRESS), " ", pieces[ou].get_aabb())
	sc.free()
