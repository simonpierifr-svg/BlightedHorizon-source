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
var heure_actuelle := 19.0                     # 19 : soleil bas ; 23 : pleine nuit
var pluie_actuelle := 0.0
var ciel_mat: ShaderMaterial
var _h_cible := 19.0; var _h_vit := 0.0; var _p_cible := 0.0; var _p_vit := 0.125
var _palier := Vector2(-1, -1); var _t_palier := 0.0; var _gouttes: MultiMeshInstance3D; var _eclats: MultiMeshInstance3D; var _son_pluie: AudioStreamPlayer; var _grillons: AudioStreamPlayer; var _vent: AudioStreamPlayer; var _tr: Texture2D
var niveau := 2; var duree_ms := 0; var est_pret := false

static var _globales := false
## variables de shader communes ; rien à faire si project.godot les déclare déjà
static func globales() -> void:
	if _globales: return
	_globales = true; var V := RenderingServer.GLOBAL_VAR_TYPE_VEC3; var F := RenderingServer.GLOBAL_VAR_TYPE_FLOAT; var T := RenderingServer.GLOBAL_VAR_TYPE_TRANSFORM
	for q: Array in [["bh_soleil", V, SOLEIL.normalized()], ["bh_astre", V, SOLEIL.normalized()], ["bh_lune", V, Vector3(-0.9, 0.44, 0.0)], ["bh_clarte", V, Vector3.ONE], ["bh_nuit", F, 0.0], ["bh_crep", F, 0.0], ["bh_pluie", F, 0.0], ["bh_maison", T, Transform3D()], ["bh_tente", T, Transform3D()]]:
		if not ProjectSettings.has_setting("shader_globals/" + q[0]): RenderingServer.global_shader_parameter_add(q[0], q[1], q[2])

func _ready() -> void:
	var t := Time.get_ticks_msec(); globales()
	relief.generer(); chrono("relief", t)
	var tr := ImageTexture.create_from_image(relief.carte); var tm := ImageTexture.create_from_image(relief.masque)
	var ms := ShaderMaterial.new(); ms.shader = load("res://monde/shaders/sol.gdshader"); ms.set_shader_parameter("tex_a", load("res://monde/textures/sol_a.png")); ms.set_shader_parameter("tex_n", load("res://monde/textures/sol_n.png")); ms.set_shader_parameter("masque", tm)
	var sol := StaticBody3D.new(); sol.name = "Sol"; sol.set_meta("matiere", "terre"); add_child(sol); relief.collision(sol); relief.tuiles(sol, ms); limites(); chrono("sol", t)
	_tr = tr; lumiere(); eau(tr)
	lieux = MondeLieux.new(); lieux.name = "Lieux"; lieux.relief = relief; add_child(lieux); lieux.construire(); chrono("lieux", t)
	veg = MondeVegetation.new(); veg.name = "Vegetation"; veg.relief = relief; veg.evites = lieux.evites; add_child(veg); veg.planter(); chrono("arbres", t); veg.sous_bois(); chrono("sous-bois", t); veg.semer(tr, tm)
	RenderingServer.global_shader_parameter_set("bh_maison", lieux.repere_maison.affine_inverse()); RenderingServer.global_shader_parameter_set("bh_tente", lieux.repere_tente.affine_inverse())
	ambiance(); qualite(niveau); _temps(); _paliers(true)
	duree_ms = Time.get_ticks_msec() - t; est_pret = true; pret.emit()

func chrono(n: String, t: int) -> void:
	if OS.get_cmdline_user_args().has("--chrono"): print("monde ", n, " ", Time.get_ticks_msec() - t, " ms")

func _process(d: float) -> void:
	var c := get_viewport().get_camera_3d(); var bouge := false
	if heure_actuelle != _h_cible: heure_actuelle = move_toward(heure_actuelle, _h_cible, _h_vit * d); bouge = true
	if pluie_actuelle != _p_cible: pluie_actuelle = move_toward(pluie_actuelle, _p_cible, _p_vit * d); bouge = true
	var v := 1.0 if c and lieux and lieux.dans_maison(c.global_position) else 0.0
	if v != _dedans: _dedans = move_toward(_dedans, v, d * (1.2 if c and c.global_position.distance_to(_oeil) < 3.0 else 1e3)); bouge = true
	if c: _oeil = c.global_position
	if bouge: _temps()
	_t_palier += d
	if _t_palier > 0.45: _paliers(false)
	if pluie_actuelle > 0.0: _suivre_pluie(c, d)
	if c and veg: veg.suivre(c.global_position)
	if c and poussiere: poussiere.global_position = c.global_position

# ------------------------------------------------------------------ heure et pluie
## 19.0 (soleil bas) à 23.0 (pleine nuit), tout de suite
func heure(h: float) -> void:
	_h_cible = clampf(h, 19.0, 23.0); heure_actuelle = _h_cible; _h_vit = 0.0; _temps()

## même chose en fondu continu, durée en secondes
func aller_heure(h: float, duree: float) -> void:
	_h_cible = clampf(h, 19.0, 23.0)
	if duree <= 0.0: heure(h)
	else: _h_vit = absf(_h_cible - heure_actuelle) / duree

## 0 (sec) à 1 (averse). Transition de 8 s pour toute la course, sauf si « tout_de_suite »
func pluie(v: float, tout_de_suite := false) -> void:
	_p_cible = clampf(v, 0.0, 1.0)
	if tout_de_suite: pluie_actuelle = _p_cible; _temps()

## vrai sous le toit de la maison, à son rez-de-chaussée ou sous la tente
func a_couvert(p: Vector3) -> bool: return lieux.a_couvert(p)

const CLES: Array[float] = [19.0, 20.0, 20.6, 21.1, 21.9, 23.0]
func _cle(v: Array) -> Variant:
	for i in CLES.size() - 1:
		if heure_actuelle <= CLES[i + 1]: return lerp(v[i], v[i + 1], clampf((heure_actuelle - CLES[i]) / (CLES[i + 1] - CLES[i]), 0.0, 1.0))
	return v[-1]

static func _direction(az: float, el: float) -> Vector3: return Vector3(cos(el) * cos(az), sin(el), cos(el) * sin(az))

## lumière, brume et exposition pour heure_actuelle et pluie_actuelle
func _temps() -> void:
	if not env: return
	var h := heure_actuelle; var p := pluie_actuelle; var s0 := SOLEIL.normalized(); var el := asin(s0.y) - deg_to_rad(13.7) * (h - 19.0); var az := atan2(s0.z, s0.x)
	var s := _direction(az + deg_to_rad(5.0) * (h - 19.0), el) if h > 19.0 else s0; var lune := _direction(deg_to_rad(180.0 + 3.0 * (h - 21.0)), deg_to_rad(16.0 + 2.5 * (h - 21.0)))
	var nuit := 1.0 - pow(1.0 - smoothstep(20.3, 21.9, h), 1.4); var crep := smoothstep(19.1, 20.5, h); var bas := clampf(1.0 - el / asin(s0.y), 0.0, 1.0)
	# une seule lumière directionnelle : le soleil s'éteint à l'horizon (20 h 47), la lune ne s'allume qu'à 21 h 03 ; la direction change dans le noir
	var de_jour := h < 20.9; var f := smoothstep(-0.5, 7.0, rad_to_deg(el)) if de_jour else smoothstep(21.05, 22.2, h)
	var astre := s if de_jour else lune; soleil.basis = Basis.looking_at(-astre)
	soleil.light_color = Color(1.0, 0.71, 0.43).lerp(Color(1.0, 0.43, 0.18), bas) if de_jour else Color(0.60, 0.74, 1.0)
	soleil.light_energy = f * (5.2 * (1.0 - 0.86 * p) if de_jour else 0.45 * (1.0 - 0.55 * p)); soleil.visible = soleil.light_energy > 0.002
	soleil.light_volumetric_fog_energy = 0.36 if de_jour else 0.5
	var clarte: Vector3 = _cle([Vector3.ONE, Vector3(0.84, 0.74, 0.74), Vector3(0.50, 0.44, 0.52), Vector3(0.20, 0.22, 0.32), Vector3(0.060, 0.080, 0.125), Vector3(0.052, 0.070, 0.112)]); clarte *= 1.0 - 0.35 * p
	for q: Array in [["bh_soleil", s], ["bh_astre", astre], ["bh_lune", lune], ["bh_clarte", clarte], ["bh_nuit", nuit], ["bh_crep", crep], ["bh_pluie", p]]: RenderingServer.global_shader_parameter_set(q[0], q[1])
	env.ambient_light_energy = (_cle([0.66, 0.70, 0.84, 2.6, 14.5, 16.0]) as float) * (1.0 if de_jour else 1.0 + 0.5 * p); env.adjustment_saturation = _cle([1.12, 1.12, 1.06, 0.95, 0.86, 0.86]) - 0.12 * p
	env.fog_light_color = (_cle([Color(0.62, 0.60, 0.57), Color(0.63, 0.55, 0.51), Color(0.52, 0.47, 0.54), Color(0.44, 0.50, 0.66), Color(0.40, 0.52, 0.78), Color(0.40, 0.52, 0.78)]) as Color).lerp(Color(0.52, 0.56, 0.60), p * 0.6)
	env.fog_light_energy = (_cle([0.55, 0.46, 0.30, 0.13, 0.045, 0.040]) as float) * (1.0 - 0.3 * p); env.fog_density = lerpf(0.0016, 0.0042, p)
	env.volumetric_fog_density = (_cle([0.0028, 0.0028, 0.0030, 0.0034, 0.0036, 0.0036]) as float) * (1.0 + 0.9 * p); env.volumetric_fog_albedo = Color(0.96, 0.93, 0.88).lerp(Color(0.72, 0.84, 1.0), maxf(nuit, p * 0.5))
	env.volumetric_fog_ambient_inject = _cle([0.16, 0.16, 0.15, 0.09, 0.03, 0.03]); env.adjustment_contrast = _cle([1.08, 1.08, 1.07, 1.03, 0.98, 0.98]); env.tonemap_agx_contrast = _cle([1.5, 1.5, 1.45, 1.35, 1.25, 1.25])
	# exposition : la borne basse monte avec la nuit, l'œil ne peut plus compenser jusqu'au gris
	var a: CameraAttributesPractical = monde_env.camera_attributes; a.auto_exposure_min_sensitivity = lerpf(_cle([36.0, 38.0, 50.0, 66.0, 76.0, 76.0]), 92.0, _dedans)          # dans la maison, l'œil n'éclaircit pas la pénombre jusqu'au gris
	if lieux: lieux.allumer(smoothstep(20.1, 20.6, h)); lieux.nuit = nuit
	_grillons = _fond(_grillons, "res://sons/ambience/Crickets.ogg", smoothstep(20.6, 21.8, h) * (1.0 - p) * 0.16)
	_son_pluie = _fond(_son_pluie, "res://sons/ambience/Rain.ogg", p * 0.5 * _abri)
	if p > 0.0 and not _gouttes: _creer_pluie()
	if _gouttes: _gouttes.visible = p > 0.0; _eclats.visible = p > 0.0; _gouttes.multimesh.visible_instance_count = int(p * [1400, 2400, 3600, 5000][niveau]); _eclats.multimesh.visible_instance_count = int(p * [150, 300, 500, 700][niveau])

## ciel (radiance) et matériaux fixes : par paliers de 3 minutes de jeu ou d'un dixième de pluie, jamais à chaque image
func _paliers(force: bool) -> void:
	var k := Vector2(roundf(heure_actuelle * 20.0), roundf(pluie_actuelle * 10.0))
	if k == _palier and not force: return
	_palier = k; _t_palier = 0.0; ciel_mat.set_shader_parameter("palier", k.x + k.y * 0.01); lieux.palier(_cle([1.0, 0.74, 0.44, 0.22, 0.08, 0.07]) * (1.0 - 0.35 * pluie_actuelle), pluie_actuelle)

func _fond(l: AudioStreamPlayer, f: String, v: float) -> AudioStreamPlayer:
	if v <= 0.001:
		if l: l.stop()
		return l
	if not l: var x: AudioStreamOggVorbis = load(f); x.loop = true; l = AudioStreamPlayer.new(); l.stream = x; add_child(l)
	l.volume_linear = v
	if not l.playing: l.play()
	return l

func _creer_pluie() -> void:
	var fait := func(sh: String, n: int, t: Vector2, centre: Vector3) -> MultiMeshInstance3D:
		var q := QuadMesh.new(); q.size = t; q.center_offset = centre; var m := ShaderMaterial.new(); m.shader = load("res://monde/shaders/%s.gdshader" % sh); m.set_shader_parameter("relief", _tr) if sh == "eclat" else null; q.material = m
		var mm := MultiMesh.new(); mm.transform_format = MultiMesh.TRANSFORM_3D; mm.mesh = q; mm.instance_count = n; for i in n: mm.set_instance_transform(i, Transform3D())
		var o := MultiMeshInstance3D.new(); o.multimesh = mm; o.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF; o.gi_mode = GeometryInstance3D.GI_MODE_DISABLED; o.custom_aabb = AABB(Vector3(-400, -100, -400), Vector3(800, 300, 800)); add_child(o); return o
	_gouttes = fait.call("pluie", 5000, Vector2(1, 1), Vector3.ZERO); _eclats = fait.call("eclat", 700, Vector2(1, 1), Vector3(0, 0.5, 0))

var _abri := 1.0; var _dedans := 0.0; var _oeil := Vector3(1e6, 0, 0)
func _suivre_pluie(c: Camera3D, d: float) -> void:
	_abri = move_toward(_abri, 0.45 if c and a_couvert(c.global_position) else 1.0, d * 1.2)
	if _son_pluie: _son_pluie.volume_linear = maxf(pluie_actuelle * 0.5 * _abri, 0.0001)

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
	soleil.light_color = Color(1.0, 0.71, 0.43); soleil.light_energy = 5.2; soleil.light_angular_distance = 0.0; soleil.shadow_enabled = true; soleil.shadow_blur = 1.4; soleil.light_volumetric_fog_energy = 0.36
	soleil.directional_shadow_blend_splits = true; soleil.directional_shadow_split_1 = 0.07; soleil.directional_shadow_split_2 = 0.2; soleil.directional_shadow_split_3 = 0.48; soleil.directional_shadow_fade_start = 0.85; soleil.shadow_normal_bias = 1.2; soleil.shadow_bias = 0.04
	env = Environment.new(); var ciel := ShaderMaterial.new(); ciel.shader = load("res://monde/shaders/ciel.gdshader"); ciel_mat = ciel
	env.background_mode = Environment.BG_SKY; env.sky = Sky.new(); env.sky.sky_material = ciel; env.sky.radiance_size = Sky.RADIANCE_SIZE_256; env.sky.process_mode = Sky.PROCESS_MODE_INCREMENTAL          # radiance étalée sur plusieurs images, relancée par paliers
	env.ambient_light_source = Environment.AMBIENT_SOURCE_SKY; env.ambient_light_energy = 0.66; env.reflected_light_source = Environment.REFLECTION_SOURCE_SKY
	env.tonemap_mode = Environment.TONE_MAPPER_AGX; env.tonemap_exposure = 0.97; env.tonemap_agx_contrast = 1.5; env.tonemap_agx_white = 12.0
	env.ssao_enabled = true; env.ssao_radius = 1.4; env.ssao_intensity = 2.2; env.ssao_power = 1.4; env.ssao_light_affect = 0.12
	env.ssil_enabled = true; env.ssil_radius = 4.0; env.ssil_intensity = 0.8
	env.ssr_enabled = true; env.ssr_max_steps = 48; env.ssr_fade_in = 0.1; env.ssr_fade_out = 2.0; env.ssr_depth_tolerance = 0.4
	env.glow_enabled = true; env.glow_intensity = 0.35; env.glow_strength = 1.0; env.glow_bloom = 0.03; env.glow_blend_mode = Environment.GLOW_BLEND_MODE_SOFTLIGHT; env.glow_hdr_threshold = 1.4
	env.fog_enabled = true; env.fog_light_color = Color(0.62, 0.60, 0.57); env.fog_light_energy = 0.55; env.fog_sun_scatter = 0.05; env.fog_density = 0.0016; env.fog_sky_affect = 0.12; env.fog_aerial_perspective = 0.25; env.fog_height = 1.5; env.fog_height_density = 0.01
	env.volumetric_fog_enabled = true; env.volumetric_fog_density = 0.0028; env.volumetric_fog_albedo = Color(0.96, 0.93, 0.88); env.volumetric_fog_anisotropy = 0.42; env.volumetric_fog_length = 110.0; env.volumetric_fog_detail_spread = 2.2; env.volumetric_fog_ambient_inject = 0.16; env.volumetric_fog_sky_affect = 0.0; env.volumetric_fog_gi_inject = 0.3
	env.adjustment_enabled = true; env.adjustment_saturation = 1.12; env.adjustment_contrast = 1.08
	var a := CameraAttributesPractical.new(); a.auto_exposure_enabled = true; a.auto_exposure_scale = 0.4; a.auto_exposure_speed = 0.6; a.auto_exposure_min_sensitivity = 36.0; a.auto_exposure_max_sensitivity = 160.0
	monde_env = WorldEnvironment.new(); monde_env.environment = env; monde_env.camera_attributes = a; add_child(monde_env)

func eau(tr: Texture2D) -> void:
	mat_eau = ShaderMaterial.new(); mat_eau.shader = load("res://monde/shaders/eau.gdshader"); mat_eau.set_shader_parameter("relief", tr)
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
	poussiere = lieux.particules(Vector3.ZERO, 420, 9.0, "grain", {"teinte": Color(1.0, 0.76, 0.46), "force": 0.55, "eclaire": true}, 0.014, Vector3(9, 3.5, 9), Vector3(0.06, 0.02, -0.03), 0.5); add_child(poussiere)
	for p: Vector2 in [Vector2(-1, 30), Vector2(6, 58), Vector2(22, -22), Vector2(64, -38), Vector2(30, 104)]: add_child(lieux.particules(Vector3(p.x, relief.hauteur(p.x, p.y) + 1.2, p.y), 16, 8.0, "grain", {"teinte": Color(0.75, 1.0, 0.35), "force": 3.5, "clignote": true}, 0.05, Vector3(8, 0.9, 8), Vector3(0.12, 0.03, 0.08), 0.9))
	nappe.call(MondeRelief.LAC, Vector3(170, 7, 170), 0.004, EAU)
	for p: Vector2 in [Vector2(84, -44), Vector2(16, -12), Vector2(6, 58), Vector2(70, -90), Vector2(126, -10), Vector2(-24, -58), Vector2(84, 10)]: nappe.call(p, Vector3(56, 6.5, 56), 0.011, relief.hauteur(p.x, p.y) - 0.6)

## 0 bas, 1 moyen, 2 haut, 3 ultra
func qualite(n: int) -> void:
	niveau = clampi(n, 0, 3); n = niveau
	veg.regler(n); get_viewport().mesh_lod_threshold = [4.0, 2.4, 1.8, 1.0][n]
	if _gouttes: _temps()
	soleil.directional_shadow_max_distance = [60.0, 90.0, 112.0, 170.0][n]; soleil.directional_shadow_mode = DirectionalLight3D.SHADOW_PARALLEL_2_SPLITS if n == 0 else DirectionalLight3D.SHADOW_PARALLEL_4_SPLITS
	RenderingServer.directional_shadow_atlas_set_size([2048, 3072, 4096, 6144][n], true)
	RenderingServer.directional_soft_shadow_filter_set_quality([RenderingServer.SHADOW_QUALITY_SOFT_VERY_LOW, RenderingServer.SHADOW_QUALITY_SOFT_LOW, RenderingServer.SHADOW_QUALITY_SOFT_MEDIUM, RenderingServer.SHADOW_QUALITY_SOFT_HIGH][n])
	RenderingServer.environment_set_volumetric_fog_volume_size([64, 80, 112, 160][n], [48, 64, 96, 128][n]); env.volumetric_fog_length = [70.0, 90.0, 110.0, 130.0][n]
	env.ssil_enabled = n >= 2; env.ssao_enabled = n >= 1; env.ssr_enabled = n >= 1; env.ssr_max_steps = [16, 24, 48, 80][n]
	mat_eau.set_shader_parameter("pas_reflet", [0, 14, 26, 40][n])
