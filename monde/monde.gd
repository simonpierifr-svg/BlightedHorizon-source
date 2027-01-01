extends Node3D
## Monde de Blighted Horizon : 400 x 400 m générés avec une graine fixe.
signal pret
const EAU := 0.0
const SOLEIL := Vector3(-0.82, 0.42, 0.47)     # direction vers le soleil (environ 24 degrés)

var relief := MondeRelief.new()
var veg: MondeVegetation
var lieux: MondeLieux
var env: Environment; var soleil: DirectionalLight3D; var monde_env: WorldEnvironment; var mat_eau: ShaderMaterial
var poussiere: GPUParticles3D
var niveau := 2; var duree_ms := 0; var est_pret := false

func _ready() -> void:
	var t := Time.get_ticks_msec()
	relief.generer(); chrono("relief", t)
	var tr := ImageTexture.create_from_image(relief.carte); var tm := ImageTexture.create_from_image(relief.masque)
	var ms := ShaderMaterial.new(); ms.shader = load("res://monde/shaders/sol.gdshader"); ms.set_shader_parameter("tex_a", load("res://monde/textures/sol_a.png")); ms.set_shader_parameter("tex_n", load("res://monde/textures/sol_n.png")); ms.set_shader_parameter("masque", tm)
	var sol := StaticBody3D.new(); sol.name = "Sol"; sol.set_meta("matiere", "terre"); add_child(sol); relief.collision(sol); relief.tuiles(sol, ms); limites(); chrono("sol", t)
	lumiere(); eau(tr)
	lieux = MondeLieux.new(); lieux.name = "Lieux"; lieux.relief = relief; add_child(lieux); lieux.construire(); chrono("lieux", t)
	veg = MondeVegetation.new(); veg.name = "Vegetation"; veg.relief = relief; veg.evites = lieux.evites; add_child(veg); veg.planter(); chrono("arbres", t); veg.sous_bois(); chrono("sous-bois", t); veg.semer(tr, tm)
	ambiance(); qualite(niveau)
	duree_ms = Time.get_ticks_msec() - t; est_pret = true; pret.emit()

func chrono(n: String, t: int) -> void:
	if OS.get_cmdline_user_args().has("--chrono"): print("monde ", n, " ", Time.get_ticks_msec() - t, " ms")

func _process(_d: float) -> void:
	var c := get_viewport().get_camera_3d()
	if c and veg: veg.suivre(c.global_position)
	if c and poussiere: poussiere.global_position = c.global_position

func _exit_tree() -> void:
	for n in get_children(): if n is AudioStreamPlayer or n is AudioStreamPlayer3D: n.stop(); n.stream = null

func hauteur(x: float, z: float) -> float: return relief.hauteur(x, z)

func depart() -> Transform3D:
	return poser(Vector2(99, -41.3), Vector2(80, -46))

func poser(p: Vector2, vers: Vector2) -> Transform3D:
	var d := (vers - p).normalized(); return Transform3D(Basis.looking_at(Vector3(d.x, 0, d.y)), Vector3(p.x, hauteur(p.x, p.y), p.y))

func lieu(nom: String) -> Transform3D:
	if lieux.reperes.has(nom): return lieux.reperes[nom]
	if nom == "colline": return poser(MondeRelief.COLLINE, MondeRelief.LAC)
	push_warning("lieu inconnu : " + nom); return depart()

func lieux_infectes() -> Array[Vector3]:
	var r: Array[Vector3] = []
	for p: Vector2 in [Vector2(58, -50), Vector2(38, -78), Vector2(52, 72), Vector2(30, 92), Vector2(126, 24), Vector2(120, -70), Vector2(12, -2), Vector2(4, 56), Vector2(-26, -62), Vector2(-67, -97.3), Vector2(88, 82), Vector2(72, -20), Vector2(20, 118), Vector2(84, 30), Vector2(-14, 128)]: r.append(Vector3(p.x, hauteur(p.x, p.y), p.y))
	return r

func matiere(p: Vector3) -> String:
	var q := relief.lire(p.x, p.z)
	if hauteur(p.x, p.z) < EAU - 0.02 and p.y < EAU + 0.4: return "eau"
	if absf(q.g) < 3.1: return "pierre"
	if absf(q.r) < 1.6 or Vector2(p.x, p.z).distance_to(MondeRelief.CAMP) < 10.0: return "boue"
	if relief.normale(p.x, p.z).y < 0.75: return "pierre"
	return "terre"

func limites() -> void:
	var c := StaticBody3D.new(); c.name = "Limites"; add_child(c)
	for i in 4:
		var s := CollisionShape3D.new(); var w := WorldBoundaryShape3D.new(); var n: Vector3 = [Vector3.RIGHT, Vector3.LEFT, Vector3.BACK, Vector3.FORWARD][i]; w.plane = Plane(n, -198.0); s.shape = w; c.add_child(s)

func lumiere() -> void:
	var s := SOLEIL.normalized()
	soleil = DirectionalLight3D.new(); soleil.name = "Soleil"; add_child(soleil); soleil.look_at_from_position(s * 50.0, Vector3.ZERO)
	soleil.light_color = Color(1.0, 0.71, 0.43); soleil.light_energy = 5.2; soleil.light_angular_distance = 0.0; soleil.shadow_enabled = true; soleil.shadow_blur = 1.4; soleil.light_volumetric_fog_energy = 0.6
	soleil.directional_shadow_blend_splits = true; soleil.directional_shadow_split_1 = 0.07; soleil.directional_shadow_split_2 = 0.2; soleil.directional_shadow_split_3 = 0.48; soleil.directional_shadow_fade_start = 0.85; soleil.shadow_normal_bias = 1.2; soleil.shadow_bias = 0.04
	env = Environment.new(); var ciel := ShaderMaterial.new(); ciel.shader = load("res://monde/shaders/ciel.gdshader"); ciel.set_shader_parameter("soleil", s)
	env.background_mode = Environment.BG_SKY; env.sky = Sky.new(); env.sky.sky_material = ciel; env.sky.radiance_size = Sky.RADIANCE_SIZE_256; env.sky.process_mode = Sky.PROCESS_MODE_QUALITY
	env.ambient_light_source = Environment.AMBIENT_SOURCE_SKY; env.ambient_light_energy = 0.66; env.reflected_light_source = Environment.REFLECTION_SOURCE_SKY
	env.tonemap_mode = Environment.TONE_MAPPER_AGX; env.tonemap_exposure = 1.15; env.tonemap_agx_contrast = 1.5; env.tonemap_agx_white = 12.0
	env.ssao_enabled = true; env.ssao_radius = 1.4; env.ssao_intensity = 2.2; env.ssao_power = 1.4; env.ssao_light_affect = 0.12
	env.ssil_enabled = true; env.ssil_radius = 4.0; env.ssil_intensity = 0.8
	env.ssr_enabled = true; env.ssr_max_steps = 48; env.ssr_fade_in = 0.1; env.ssr_fade_out = 2.0; env.ssr_depth_tolerance = 0.4
	env.glow_enabled = true; env.glow_intensity = 0.35; env.glow_strength = 1.0; env.glow_bloom = 0.03; env.glow_blend_mode = Environment.GLOW_BLEND_MODE_SOFTLIGHT; env.glow_hdr_threshold = 1.4
	env.fog_enabled = true; env.fog_light_color = Color(0.62, 0.60, 0.57); env.fog_light_energy = 0.55; env.fog_sun_scatter = 0.12; env.fog_density = 0.0016; env.fog_sky_affect = 0.12; env.fog_aerial_perspective = 0.25; env.fog_height = 1.5; env.fog_height_density = 0.01
	env.volumetric_fog_enabled = true; env.volumetric_fog_density = 0.0028; env.volumetric_fog_albedo = Color(0.96, 0.93, 0.88); env.volumetric_fog_anisotropy = 0.42; env.volumetric_fog_length = 110.0; env.volumetric_fog_detail_spread = 2.2; env.volumetric_fog_ambient_inject = 0.16; env.volumetric_fog_sky_affect = 0.0; env.volumetric_fog_gi_inject = 0.3
	env.sdfgi_use_occlusion = true; env.sdfgi_cascades = 4; env.sdfgi_min_cell_size = 0.3; env.sdfgi_energy = 0.55; env.sdfgi_bounce_feedback = 0.2; env.sdfgi_y_scale = Environment.SDFGI_Y_SCALE_75_PERCENT; env.sdfgi_read_sky_light = true
	env.adjustment_enabled = true; env.adjustment_saturation = 1.12; env.adjustment_contrast = 1.08
	var a := CameraAttributesPractical.new(); a.auto_exposure_enabled = true; a.auto_exposure_scale = 0.4; a.auto_exposure_speed = 0.6; a.auto_exposure_min_sensitivity = 75.0; a.auto_exposure_max_sensitivity = 160.0
	monde_env = WorldEnvironment.new(); monde_env.environment = env; monde_env.camera_attributes = a; add_child(monde_env)

func eau(tr: Texture2D) -> void:
	mat_eau = ShaderMaterial.new(); mat_eau.shader = load("res://monde/shaders/eau.gdshader"); mat_eau.set_shader_parameter("relief", tr); mat_eau.set_shader_parameter("soleil", SOLEIL.normalized())
	var m := MeshInstance3D.new(); m.name = "Lac"; var p := PlaneMesh.new(); p.size = Vector2(172, 172); p.subdivide_width = 85; p.subdivide_depth = 85; m.mesh = p; m.material_override = mat_eau; m.position = Vector3(MondeRelief.LAC.x, EAU, MondeRelief.LAC.y); m.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF; m.gi_mode = GeometryInstance3D.GI_MODE_DISABLED; add_child(m)

func ambiance() -> void:
	var nappe := func(c: Vector2, t: Vector3, d: float, y: float) -> void:
		var f := FogVolume.new(); f.shape = RenderingServer.FOG_VOLUME_SHAPE_BOX; f.size = t; var m := ShaderMaterial.new(); m.shader = load("res://monde/shaders/brume.gdshader"); m.set_shader_parameter("densite", d); f.material = m; f.position = Vector3(c.x, y + t.y * 0.5 - 0.4, c.y); add_child(f)
	var son := func(f: String, p: Vector3, db: float, portee: float) -> void:
		var x: AudioStream = load(f); if x is AudioStreamWAV: x.loop_mode = AudioStreamWAV.LOOP_FORWARD; x.loop_end = x.data.size() / 2
		else: x.loop = true
		var l: Node = AudioStreamPlayer.new() if portee == 0.0 else AudioStreamPlayer3D.new(); l.stream = x; l.volume_db = db; add_child(l)
		if portee > 0.0: l.position = p; l.unit_size = 4.0; l.max_distance = portee
		l.autoplay = true; l.play()
	son.call("res://sons/ambience/WindDay.ogg", Vector3.ZERO, -13.0, 0.0); son.call("res://monde/sons/feu.wav", lieu("camp").origin, -2.0, 45.0)
	for a in 4: var q := MondeRelief.LAC + Vector2.from_angle(a * TAU / 4.0 - 0.15) * 58.0; son.call("res://monde/sons/rive.wav", Vector3(q.x, 0.2, q.y), -8.0, 50.0)
	poussiere = lieux.particules(Vector3.ZERO, 420, 9.0, "grain", {"teinte": Color(1.0, 0.76, 0.46), "force": 0.55}, 0.014, Vector3(9, 3.5, 9), Vector3(0.06, 0.02, -0.03), 0.5); add_child(poussiere)
	for p: Vector2 in [Vector2(-1, 30), Vector2(6, 58), Vector2(22, -22), Vector2(64, -38), Vector2(30, 104)]: add_child(lieux.particules(Vector3(p.x, relief.hauteur(p.x, p.y) + 1.2, p.y), 16, 8.0, "grain", {"teinte": Color(0.75, 1.0, 0.35), "force": 3.5, "clignote": true}, 0.05, Vector3(8, 0.9, 8), Vector3(0.12, 0.03, 0.08), 0.9))
	nappe.call(MondeRelief.LAC, Vector3(170, 7, 170), 0.007, EAU)
	for p: Vector2 in [Vector2(84, -44), Vector2(16, -12), Vector2(6, 58), Vector2(70, -90), Vector2(126, -10), Vector2(-24, -58), Vector2(84, 10)]: nappe.call(p, Vector3(56, 6.5, 56), 0.011, relief.hauteur(p.x, p.y) - 0.6)

## 0 bas, 1 moyen, 2 haut, 3 ultra
func qualite(n: int) -> void:
	niveau = clampi(n, 0, 3); n = niveau
	veg.regler(n)
	soleil.directional_shadow_max_distance = [60.0, 90.0, 130.0, 170.0][n]; soleil.directional_shadow_mode = DirectionalLight3D.SHADOW_PARALLEL_2_SPLITS if n == 0 else DirectionalLight3D.SHADOW_PARALLEL_4_SPLITS
	RenderingServer.directional_shadow_atlas_set_size([2048, 3072, 4096, 6144][n], true)
	RenderingServer.directional_soft_shadow_filter_set_quality([RenderingServer.SHADOW_QUALITY_SOFT_VERY_LOW, RenderingServer.SHADOW_QUALITY_SOFT_LOW, RenderingServer.SHADOW_QUALITY_SOFT_MEDIUM, RenderingServer.SHADOW_QUALITY_SOFT_HIGH][n])
	RenderingServer.environment_set_volumetric_fog_volume_size([64, 80, 112, 160][n], [48, 64, 96, 128][n]); env.volumetric_fog_length = [70.0, 90.0, 110.0, 130.0][n]
	env.sdfgi_enabled = n >= 3; env.ssil_enabled = n >= 2; env.ssao_enabled = n >= 1; env.ssr_enabled = n >= 1; env.ssr_max_steps = [16, 24, 48, 80][n]
	mat_eau.set_shader_parameter("pas_reflet", [0, 14, 26, 40][n])
