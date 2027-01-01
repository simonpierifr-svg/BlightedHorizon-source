extends Node3D
## Essai : photo.sh --resolution 960x540 --fixed-fps 30 res://monde/essai.tscn -- vue1,vue2 [q=2] [i=24] [nom=suffixe] [heure sans rapport]
const VUES := {
	"depart": [99, -41.3, 80, -46, 0], "foret": [74, 12, 50, 26, 1], "sentier": [70, -48.3, 40, -42, -1], "lac": [-6, 47, -60, 66, -3], "lac2": [-40, 118, -20, 40, -2], "maison": [58, -46, 46, -64, 5], "maison2": [34, -50, 47, -66, 6], "camp": [62, 78, 44, 88, 0], "camp2": [32, 78, 48, 90, 0],
	"maison3": [41, -59, 48, -66, 8], "camp3": [50, 79, 45, 88, -5], "route2": [128, 30, 131, 40, -8], "intro": [143, 42.3, 134, 34, -4], "interieur": [46.2, -64.2, 50.5, -69, 3],
	"route": [124.5, 18, 131, 60, -2], "colline": [-93, -89, -70, 40, -9], "falaise": [-86, -52, -97, -84, 8], "sol": [70, -48.3, 66, -48, -30], "ponton": [-4, 42, -24, 52, -4]}
func _ready() -> void:
	get_window().mode = Window.MODE_WINDOWED; get_window().size = Vector2i(960, 540)
	var a := OS.get_cmdline_user_args(); var q := 2; var im := 24; var suf := ""; var mesures := false
	for x in a:
		if x.begins_with("q="): q = int(x.substr(2))
		if x.begins_with("i="): im = int(x.substr(2))
		if x.begins_with("nom="): suf = "_" + x.substr(4)
	var m: Node3D = load("res://monde/monde.tscn").instantiate(); m.niveau = q; add_child(m); print("génération ", m.duree_ms, " ms, arbres ", m.veg.nb_arbres)
	if DisplayServer.get_name() == "headless": get_tree().quit(); return
	var c := Camera3D.new(); c.fov = 65; c.far = 700; c.near = 0.08; add_child(c); c.current = true; m.monde_env.camera_attributes.auto_exposure_speed = 25.0          # converge en peu d'images
	var lampe := SpotLight3D.new(); lampe.light_color = Color(1.0, 0.955, 0.87); lampe.light_energy = 60.0; lampe.spot_range = 48.0; lampe.spot_angle = 31.0; lampe.spot_angle_attenuation = 0.35; lampe.shadow_enabled = true; lampe.visible = false; lampe.position = Vector3(0.2, -0.15, 0); c.add_child(lampe)
	for v0 in a[0].split(","):
		# réglage à la volée pour comparer : vue!soleil.shadow_bias=0.1!env.ssao_enabled=0
		var v := v0.get_slice("!", 0); var p: Array; var marque := ""
		for r in v0.split("!").slice(1):
			var c0 := r.get_slice("=", 0)
			if c0 == "heure": m.heure(float(r.get_slice("=", 1))); marque += "_h" + r.get_slice("=", 1); continue
			if c0 == "pluie": m.pluie(float(r.get_slice("=", 1)), true); marque += "_p" + r.get_slice("=", 1); continue
			if c0 == "lampe": lampe.visible = r.get_slice("=", 1) == "1"; marque += "_lampe" if lampe.visible else ""; continue
			if c0 == "qualite": m.qualite(int(r.get_slice("=", 1))); marque += "_q" + r.get_slice("=", 1); continue
			m.get(c0.get_slice(".", 0)).set(c0.get_slice(".", 1), str_to_var(r.get_slice("=", 1))); marque += "_" + r.get_slice(".", 1).replace("=", "")
		m._paliers(true)
		if VUES.has(v): p = VUES[v].duplicate(); c.position = Vector3(p[0], maxf(m.hauteur(p[0], p[1]), 0.0) + 1.7, p[1])
		elif v.begins_with("@"): var t: Transform3D = m.lieu(v.substr(1)); c.position = t.origin + Vector3(0, 1.7, 0); p = [0, 0, t.origin.x - t.basis.z.x * 9.0, t.origin.z - t.basis.z.z * 9.0, -4]; print(v, t.origin)
		else:
			p = []
			for f in v.split(":"): p.append(float(f))
			c.position = Vector3(p[0], m.hauteur(p[0], p[1]) + (p[5] if p.size() > 5 else 1.7), p[1])
		var d := Vector3(p[2] - c.position.x, 0, p[3] - c.position.z).normalized(); c.basis = Basis.looking_at(d) * Basis(Vector3.RIGHT, deg_to_rad(p[4]))
		var t0 := Time.get_ticks_msec()
		for i in im: await get_tree().process_frame
		await RenderingServer.frame_post_draw
		get_viewport().get_texture().get_image().save_png("res://captures/monde_%s%s.png" % [v.replace(":", "_").replace("@", "lieu_") + marque, suf])
		print(v, " : ", RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_TOTAL_PRIMITIVES_IN_FRAME) / 1e6, " M triangles, ", RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_TOTAL_DRAW_CALLS_IN_FRAME), " appels, mémoire vidéo ", RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_VIDEO_MEM_USED) / 1048576, " Mo, ", (Time.get_ticks_msec() - t0) / im, " ms/image (logiciel) ; ombres ", get_viewport().get_render_info(Viewport.RENDER_INFO_TYPE_SHADOW, Viewport.RENDER_INFO_PRIMITIVES_IN_FRAME) / 1e6, " M / ", get_viewport().get_render_info(Viewport.RENDER_INFO_TYPE_SHADOW, Viewport.RENDER_INFO_DRAW_CALLS_IN_FRAME))
	get_tree().quit()
