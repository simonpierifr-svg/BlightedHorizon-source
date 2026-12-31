extends SceneTree
func _init() -> void:
	var r := Node3D.new(); root.add_child(r); await process_frame
	var e := WorldEnvironment.new(); var v := Environment.new(); v.background_mode = Environment.BG_COLOR; v.background_color = Color(0.25,0.27,0.28); v.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR; v.ambient_light_color = Color(0.7,0.75,0.8); v.ambient_light_energy = 0.5; v.tonemap_mode = Environment.TONE_MAPPER_AGX; v.ssao_enabled = true; e.environment = v; r.add_child(e)
	var s := DirectionalLight3D.new(); s.rotation_degrees = Vector3(-35, 155, 0); s.light_energy = 1.5; s.shadow_enabled = true; r.add_child(s)
	var p := RadioCamp.poste(); r.add_child(p); p.allumer()
	var x := 0.5
	for l in [["bh_batterie", Vector3(.26,.23,.2)], ["ammo_box", Vector3(.1,.2,.28)], ["medical_box", Vector3(.52,.2,.36)], ["bh_fusible", Vector3(.1,.05,.05)]]:
		var o := ObjetMission.creer(l[0], "x", l[1]); r.add_child(o); o.position = Vector3(x, 0, 0); x += 0.42
	var g := MeshInstance3D.new(); g.mesh = PlaneMesh.new(); g.mesh.size = Vector2(9, 9); r.add_child(g)
	var c := Camera3D.new(); c.fov = 38; r.add_child(c); c.look_at_from_position(Vector3(0.6, 0.7, -2.2), Vector3(0.65, 0.18, 0)); c.current = true
	for i in 8: await process_frame
	await RenderingServer.frame_post_draw; root.get_texture().get_image().save_png("captures/radio.png"); quit()
