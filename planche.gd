extends SceneTree
# planche de contrôle : godot --path . -s planche.gd -- nom1,nom2,... sortie.png
func _init():
	var a := OS.get_cmdline_user_args(); var noms := a[0].split(","); var r := Node3D.new(); root.add_child(r)
	var e := WorldEnvironment.new(); var v := Environment.new(); v.background_mode = Environment.BG_COLOR; v.background_color = Color(0.5,0.55,0.6); v.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR; v.ambient_light_color = Color.WHITE; v.ambient_light_energy = 0.5; v.tonemap_mode = Environment.TONE_MAPPER_AGX; e.environment = v; r.add_child(e)
	var s := DirectionalLight3D.new(); s.rotation_degrees = Vector3(-40, 35, 0); s.light_energy = 1.6; r.add_child(s)
	var n := noms.size(); var col := int(ceil(sqrt(n * 1.8)))
	await process_frame
	for i in n:
		var p = load("res://import/%s/%s.gltf" % [noms[i], noms[i]]); if p == null: print("ABSENT ", noms[i]); continue
		var o: Node3D = p.instantiate(); r.add_child(o); var ap: AnimationPlayer = o.find_child("AnimationPlayer", true, false)
		if ap and ap.has_animation("walk"): ap.play("walk"); ap.seek(0.4, true)
		var b := AABB(); var pr := true
		for m in o.find_children("*", "MeshInstance3D", true, false):
			var bb: AABB = m.global_transform * m.get_aabb() if m.skin == null else AABB(Vector3(-0.5,0,-0.4), Vector3(1,1.9,0.8)); b = bb if pr else b.merge(bb); pr = false
		print(noms[i], " taille ", b.size, " bas ", b.position.y)
		var k: float = 1.7 / max(b.size.x, b.size.y, b.size.z); o.scale *= k; o.position = Vector3((i % col) * 2.0, -(i / col) * 2.0, 0) - (b.position + b.size / 2) * k
	var c := Camera3D.new(); c.projection = Camera3D.PROJECTION_ORTHOGONAL; var li := int(ceil(float(n) / col)); c.size = maxf(li * 2.0, col * 2.0 / 1.78) + 0.2; c.position = Vector3(col - 1.0, -(li - 1.0), 12); r.add_child(c); c.current = true
	for i in 8: await process_frame
	await RenderingServer.frame_post_draw; root.get_texture().get_image().save_png(a[1]); quit()
