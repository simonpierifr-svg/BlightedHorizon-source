extends SceneTree
## Images de contrôle : /home/user/godot/photo.sh --resolution 960x540 --fixed-fps 30 -s infectes/essais/photos.gd -- <cas> <dossier de sortie>
var scene: Node3D
var monde: Node3D
var cam: Camera3D
var sortie := ""
var soleil: DirectionalLight3D
func _init() -> void: _go.call_deferred()
func _go() -> void:
	var a := OS.get_cmdline_user_args(); sortie = a[1]
	root.size = Vector2i(960, 540)
	scene = Node3D.new(); root.add_child(scene); current_scene = scene
	var e := WorldEnvironment.new(); var v := Environment.new(); v.background_mode = Environment.BG_SKY; v.sky = Sky.new(); var pm := ProceduralSkyMaterial.new(); pm.sky_top_color = Color(0.22, 0.27, 0.33); pm.sky_horizon_color = Color(0.62, 0.55, 0.46); pm.ground_bottom_color = Color(0.05, 0.05, 0.05); pm.ground_horizon_color = Color(0.4, 0.36, 0.3); v.sky.sky_material = pm
	v.tonemap_mode = Environment.TONE_MAPPER_AGX; v.ambient_light_source = Environment.AMBIENT_SOURCE_SKY; v.ambient_light_energy = 0.8; v.ssao_enabled = true; e.environment = v; scene.add_child(e)
	soleil = DirectionalLight3D.new(); soleil.rotation_degrees = Vector3(-28, 38, 0); soleil.light_color = Color(1.0, 0.86, 0.68); soleil.light_energy = 2.0; soleil.shadow_enabled = true; soleil.directional_shadow_max_distance = 30.0; scene.add_child(soleil)
	monde = load("res://infectes/essais/faux_monde.gd").new(); scene.add_child(monde)
	cam = Camera3D.new(); scene.add_child(cam); cam.current = true; cam.fov = 40
	await images(2); await call("photo_" + a[0]); quit()
func images(n: int) -> void: for i in n: await process_frame
func vise(p: Vector3, c: Vector3) -> void: cam.global_position = p; cam.look_at(c)
func prend(nom: String) -> void:
	await RenderingServer.frame_post_draw; root.get_texture().get_image().save_png("%s/%s.png" % [sortie, nom]); print("image ", nom)
func creer(m: String, x: float, z: float, cap := 180.0, g := 5, ia := false) -> Node3D:
	var i: Node3D = load("res://infectes/infecte.tscn").instantiate(); i.modele = m; i.graine = g; i.ia = ia; i.monde = monde; i.position = Vector3(x, monde.hauteur(x, z) + 0.02, z); i.rotation.y = deg_to_rad(cap); scene.add_child(i); return i
func coller(noms: Array, sorti: String, col: int) -> void:
	var im: Array = noms.map(func(n: String) -> Image: return Image.load_from_file("%s/%s.png" % [sortie, n])); var w: int = im[0].get_width(); var h: int = im[0].get_height()
	var r := Image.create(w * col, h * int(ceil(im.size() / float(col))), false, Image.FORMAT_RGB8)
	for k in im.size(): im[k].convert(Image.FORMAT_RGB8); r.blit_rect(im[k], Rect2i(0, 0, w, h), Vector2i(k % col * w, k / col * h))
	r.save_png("%s/%s.png" % [sortie, sorti])

const M := ["Rodeur", "Femme", "Hazmat", "Ouvrier", "Soldat", "Ecorche"]
func photo_modeles() -> void:
	for k in 6: creer(M[k], -3.0 + k * 1.2, 6, 180, 3 + k)
	vise(Vector3(0, 3.0, 12.4), Vector3(0, 2.4, 6)); cam.fov = 44; await images(14); await prend("modeles")
	for i in scene.get_children(): if i is CharacterBody3D: i.rotation.y = 0; i._cap = 0
	await images(4); await prend("modeles_dos")
func photo_visages() -> void:
	var l: Array = []
	for k in 6: l.append(creer(M[k], -5.0 + k * 2, 6, 180, 3 + k))
	cam.fov = 22; await images(12); var n: Array = []
	for k in 6:
		var t: Vector3 = l[k].zones["Head"].global_position + Vector3(0, 0.06, 0); vise(t + Vector3(0.12, 0.02, 1.35), t); await images(2); await prend("v%d" % k); n.append("v%d" % k)
	coller(n, "visages", 3)
func photo_marche() -> void:
	var i := creer("Ouvrier", 0, 6, 90, 4); var n: Array = []; i._v_voulue = 0.85; await images(20)
	for k in 6: vise(i.global_position + Vector3(0.2, 1.2, 5.0), i.global_position + Vector3(-0.1, 0.9, 0)); await images(1); await prend("m%d" % k); n.append("m%d" % k); await images(5)
	coller(n, "marche", 3); i._v_voulue = 3.4; await images(40); n.clear()
	for k in 6: vise(i.global_position + Vector3(0.0, 1.2, 5.0), i.global_position + Vector3(-0.3, 0.9, 0)); await images(1); await prend("c%d" % k); n.append("c%d" % k); await images(2)
	coller(n, "course", 3)
func photo_attaque() -> void:
	var j: Node3D = load("res://infectes/essais/faux_joueur.gd").new(); scene.add_child(j); j.global_position = Vector3(0, monde.hauteur(0, 6), 6)
	var i := creer("Rodeur", 0, 4.4, 180, 4, true); i.joueur = j; var n: Array = []; i.perception = 1.0; i._vu_a = 0.0; i._reperer()
	vise(Vector3(1.3, 3.1, 8.2), Vector3(0, 2.7, 4.6)); cam.fov = 50; var k := 0
	while k < 6:
		await images(4)
		if (i.etat == 4 and i._frappe_t > 0.35) or k > 0: await prend("a%d" % k); n.append("a%d" % k); k += 1
	coller(n, "attaque", 3); print("coups ", j.coups)
func photo_chute() -> void:
	var i := creer("Soldat", 0, 6, 150, 4); i._v_voulue = 0.8; var n: Array = []; await images(16); i._v_voulue = 0.8
	vise(Vector3(2.6, 2.9, 10.2), Vector3(0.2, 2.0, 6.0)); cam.fov = 46; await images(2)
	var p: Vector3 = i.zones["Torso"].global_position + Vector3(0.05, 0.05, 0.16); i.toucher(30, p, Vector3(-0.35, -0.05, -1), "Torso", 9.0); await images(2); await prend("t0"); await images(8)
	p = i.zones["Head"].global_position + Vector3(0, 0.05, 0.1); i.toucher(200, p, Vector3(-0.35, -0.05, -1), "Head", 9.0)
	for k in [2, 6, 7, 8, 10, 30]: await images(k); await prend("t%d" % (n.size() + 1)); n.append("t%d" % (n.size() + 1))
	coller(["t0"] + n.slice(0, 5), "chute", 3); await images(150)
	var h: Vector3 = i.zones["Hips"].global_position; vise(h + Vector3(1.4, 1.5, 1.9), h); await images(3); await prend("corps_sol")
func photo_corps() -> void:
	var l: Array = []
	for k in 6: var i := creer(M[k], -3.0 + (k % 3) * 2.6, 3 + (k / 3) * 3.0, 40 + k * 100, 40 + k); i._v_voulue = [0.0, 3.2, 0.8, 0.0, 3.2, 0.8][k]; l.append(i)
	await images(30)
	for k in 6: var i: Node3D = l[k]; var os: String = ["Head", "Torso", "LeftUpLeg_02", "Torso", "Hips", "Head"][k]; var d := Vector3(sin(k * 1.7), 0, cos(k * 1.7)); i.toucher(500, i.zones[os].global_position - d * 0.12, d, os, 10.0)
	await images(200); var c := Vector3.ZERO; for i in l: c += i.zones["Hips"].global_position / 6.0
	vise(c + Vector3(0.5, 5.0, 5.0), c); cam.fov = 55; await images(3); await prend("corps")
func photo_essai() -> void:
	var i := creer("Rodeur", 0, 6, 180, 4); vise(Vector3(0.8, 3.0, 9.4), Vector3(0, 2.4, 6)); await images(10); await prend("essai")

func photo_yeux() -> void:
	# visages au repos, de face, sans éclairage : sert à relever la position des yeux (image de 0,30 m de haut)
	var n: Array = []; cam.projection = Camera3D.PROJECTION_ORTHOGONAL; cam.size = 0.16
	for m: String in M:
		var i: Node3D = Node3D.new(); scene.add_child(i); i.position = Vector3(0, 100, 0); var me := MeshInstance3D.new(); me.mesh = load("res://infectes/modeles/%s.res" % m); var ma := StandardMaterial3D.new(); ma.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED; ma.albedo_texture = load("res://import/Infecte_%s/Infecte_%s_corps_base.jpg" % [m, m]); me.material_override = ma; i.add_child(me)
		cam.global_position = Vector3(0, 101.66, -1); cam.rotation = Vector3(0, PI, 0); await images(3); await prend("y_" + m); n.append("y_" + m); i.free()
	coller(n, "yeux", 3)

func photo_monde() -> void:
	# dans le vrai monde : groupe qui arrive sur le joueur, puis combat
	for n in scene.get_children(): if n is WorldEnvironment or n is DirectionalLight3D or n == monde: n.queue_free()
	await images(1); monde = load("res://monde/monde.tscn").instantiate(); scene.add_child(monde); var t := 0
	while monde.lieux_infectes().is_empty() and t < 100: await images(1); t += 1
	await images(6); var d: Transform3D = monde.lieu("camp") if monde.has_method("lieu") else monde.depart(); var av := -d.basis.z; av.y = 0.0; av = av.normalized(); var lat := av.cross(Vector3.UP)
	cam.fov = 60; cam.global_position = d.origin + Vector3.UP * 1.65; cam.look_at(cam.global_position + av * 5 + Vector3.DOWN * 0.45); cam.current = true
	var l: Array = []
	for k in 6:
		var p: Vector3 = d.origin + av * [3.4, 5.2, 6.4, 8.5, 10.0, 12.0][k] + lat * [-0.7, 1.4, -2.4, 2.6, 0.2, -3.2][k]; var i := creer(M[(k * 5 + 4) % 6], p.x, p.z, rad_to_deg(atan2(av.x, av.z)), 50 + k); i._v_voulue = [1.0, 3.2, 0.9, 3.4, 3.2, 0.9][k]; l.append(i)
	await images(12); await prend("monde1")
	var v: Node3D = l[0]; v.toucher(400, v.zones["Torso"].global_position - av * 0.15, av, "Torso", 14.0); await images(4); await prend("monde2"); await images(9); await prend("monde3")

## Compare un ancien shader (3e argument, facultatif) au nouveau, de près, et mesure rugosité et spéculaire réels à l'écran.
func photo_matiere() -> void:
	var a := OS.get_cmdline_user_args(); var l: Array = []; var codes := {"n": (load("res://infectes/infecte.gdshader") as Shader).code}
	if a.size() > 2: codes["a"] = FileAccess.get_file_as_string(a[2])
	for k in 6: l.append(creer(M[k], -5.0 + k * 2, 6, 180, 3 + k))
	cam.fov = 26; await images(12); var w: Environment = scene.get_child(0).environment
	for v: String in codes:
		for mes: bool in [false, true]:
			var s := Shader.new(); s.code = codes[v]
			if mes: s.code = s.code.replace("diffuse_burley, specular_schlick_ggx", "unshaded").insert(s.code.replace("diffuse_burley, specular_schlick_ggx", "unshaded").rfind("}"), "\tALBEDO = vec3(ROUGHNESS, SPECULAR, 1.0); EMISSION = vec3(0.0);\n")
			w.tonemap_mode = Environment.TONE_MAPPER_LINEAR if mes else Environment.TONE_MAPPER_AGX; w.background_mode = Environment.BG_COLOR if mes else Environment.BG_SKY; w.background_color = Color.BLACK
			var n: Array = []; var r: Array = []
			for i in l: i.visible = true; i._mat.shader = s
			for k in 6:
				var t: Vector3 = l[k].zones["Head"].global_position + Vector3(0, -0.06, 0); vise(t + Vector3(0.22, 0.05, 1.15), t); await images(2); var nom := "%s%s%d" % [v, "r" if mes else "", k]; await prend(nom); n.append(nom)
				if mes:
					var im := Image.load_from_file("%s/%s.png" % [sortie, nom]); var ru: Array = []; var sp := 0.0
					for y in range(0, im.get_height(), 3): for x in range(0, im.get_width(), 3):
						var c := im.get_pixel(x, y)
						if c.b > 0.97: ru.append(c.srgb_to_linear().r); sp += c.srgb_to_linear().g
					ru.sort(); var nb := ru.size(); print("mesure %s %s : rugosité 5%% %.2f, médiane %.2f, 95%% %.2f ; spéculaire moyen %.2f (%d points)" % [v, M[k], ru[nb / 20], ru[nb / 2], ru[nb * 19 / 20], sp / nb, nb])
			coller(n, ("matiere_" if not mes else "rugosite_") + v, 3)

## Tout le contrôle en un seul lancement, pour ne pas occuper la file de rendu.
func photo_lot() -> void:
	for cas: String in ["chute", "marche", "matiere"]:
		await call("photo_" + cas); for i in scene.get_children(): if i is CharacterBody3D: i.free()
		await images(3)
