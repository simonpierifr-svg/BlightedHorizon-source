extends Node3D
## Feu au sol, explosion, fumée dense et gerbe d'eau. Images calculées par simulation de fluide (voir CREDITS).
## const Effets := preload("res://effets_jeu/effets_sol.gd")
## Effets.feu(parent, position, 2.1, 8.0) ; Effets.explosion(parent, position, 4.0) ; Effets.fumee(parent, position, 20.0) ; Effets.eau(parent, position, 1.0)
## Chaque appel rend le noeud créé, qui se supprime seul. Aucun dégât, aucune secousse : à l'appelant de les donner.

const D := "res://effets_jeu/"
const SANS := GeometryInstance3D.SHADOW_CASTING_SETTING_OFF

var _age := 0.0
var _fin := 10.0                 ## suppression du noeud
var _arret := INF                ## fin de l'émission
var _lampe: OmniLight3D
var _force := 0.0
var _mode := ""
var _emet: Array[GPUParticles3D] = []
var _flammes: Array[ShaderMaterial] = []
var _trace: Decal
var _son: AudioStreamPlayer3D
var _son_db := 0.0
var _h := randf() * 50.0
var _onde: ShaderMaterial
var _vie_onde := 1.0

# ------------------------------------------------------------------ appels publics

## points : départs de flammes relatifs à la position (facultatif), pour épouser le terrain et s'arrêter aux murs.
static func feu(parent: Node, position: Vector3, rayon := 2.0, duree := 8.0, points := PackedVector3Array()) -> Node3D:
	var e := _creer(parent, position, "feu"); var r := maxf(rayon, 0.3); e._arret = duree - 0.9; e._fin = duree + 5.0; var surf := clampf(r * r / 4.0, 0.25, 4.0)
	# nappe basse, grandes flammes au centre, souffle d'allumage
	var bas: GPUParticles3D = e._jet_flammes(int(clampf(26.0 * surf, 8, 70)), 1.5, Vector2(0.62, 0.95), 0.75, 1.25, r, points, 4.2); e._emet.append(bas)
	var haut: GPUParticles3D = e._jet_flammes(int(clampf(9.0 * surf, 4, 22)), 1.9, Vector2(1.15, 2.0), 0.7, 1.2, r * 0.55, points, 4.6); e._emet.append(haut)
	var g: GPUParticles3D = e._bouffee("explosion", 3, 0.75, r * 1.25, {"feu": 5.0, "debut": 4.0, "fin": 30.0, "teinte": Color(0.10, 0.09, 0.085), "opacite": 0.75, "disparait": 0.35, "apparait": 0.1}, 0.9, r * 0.35, Vector3(0, r * 0.35, 0)); g.one_shot = true; g.explosiveness = 0.95; g.emitting = true
	var fu: GPUParticles3D = e._bouffee("fumee", int(clampf(12.0 * sqrt(surf), 6, 22)), 4.2, r * 1.15, {"teinte": Color(0.075, 0.068, 0.062), "opacite": 0.62, "disparait": 0.3, "apparait": 0.16, "courbe": 0.8}, 1.45, r * 0.4, Vector3(0, 1.5 + r * 0.25, 0)); fu.amount_ratio = 1.0; e._emet.append(fu)
	var b: GPUParticles3D = e._traits(int(26 * surf), 1.7, 0.010, 0.05, 0.5, 2.4, 30.0, Vector3(0.25, 0.9, 0.1), 7.0, 1.6, r * 0.7); b.emitting = true; e._emet.append(b)
	e._eclairer(Color(1.0, 0.47, 0.15), 4.5 + 2.2 * r, 6.0 + 3.2 * r, Vector3(0, 0.55 + 0.25 * r, 0)); e._bruler(r * 1.25, 1.2, duree + 40.0, true)
	e._son = e._jouer("res://monde/sons/feu.wav", -1.0, 0.92, 7.0 + r * 2.0, true); e._son_db = -1.0; e._jouer("res://joueur/sons/embrase.wav", 2.0, 0.9, 9.0); return e

static func explosion(parent: Node, position: Vector3, rayon := 4.0) -> Node3D:
	var e := _creer(parent, position, "explosion"); var r := maxf(rayon, 0.5); e._fin = 14.0; var t := clampf(r / 4.0, 0.5, 2.0)
	# boule de feu : une grande et trois petites, décalées, qui deviennent de la fumée noire
	var a: GPUParticles3D = e._bouffee("explosion", 1, 2.9 * sqrt(t), r * 2.5, {"feu": 9.0, "debut": 2.0, "courbe": 0.62, "teinte": Color(0.085, 0.076, 0.068), "disparait": 0.35, "apparait": 0.01}, 1.35, 0.01, Vector3(0, r * 0.7, 0), 0.25)
	var b: GPUParticles3D = e._bouffee("explosion", 4, 2.3 * sqrt(t), r * 1.5, {"feu": 8.0, "debut": 1.0, "courbe": 0.6, "teinte": Color(0.10, 0.09, 0.08), "disparait": 0.3, "apparait": 0.01}, 1.4, r * 0.42, Vector3(0, r * 0.42, 0), 1.0)
	# fumée qui reste et poussière au ras du sol
	var c: GPUParticles3D = e._bouffee("fumee", 9, 7.5, r * 1.5, {"teinte": Color(0.15, 0.138, 0.125), "opacite": 0.72, "disparait": 0.25, "apparait": 0.09, "courbe": 0.75}, 1.9, r * 0.45, Vector3(0, r * 0.6, 0), 0.55)
	var p: GPUParticles3D = e._bouffee("fumee", 14, 3.4, r * 0.85, {"teinte": Color(0.27, 0.225, 0.175), "opacite": 0.6, "disparait": 0.2, "apparait": 0.05, "courbe": 0.55}, 2.1, r * 0.35, Vector3(0, r * 0.14, 0), 0.0); var mp := p.process_material as ParticleProcessMaterial
	mp.direction = Vector3.RIGHT; mp.spread = 180.0; mp.flatness = 1.0; mp.initial_velocity_min = r * 0.9; mp.initial_velocity_max = r * 1.9; mp.damping_min = r * 0.9; mp.damping_max = r * 1.3
	var s: GPUParticles3D = e._traits(int(90 * t), 1.5, 0.018, 0.45, r * 2.2, r * 6.5, 78.0, Vector3(0, -9.8, 0), 22.0, 0.4, r * 0.15, 1.2); var s2: GPUParticles3D = e._traits(int(50 * t), 3.4, 0.012, 0.07, 0.8, r * 1.6, 70.0, Vector3(0.3, -0.5, 0.1), 9.0, 1.8, r * 0.5)
	var m: GPUParticles3D = e._mottes(int(44 * t), r)
	for g: GPUParticles3D in [a, b, c, p, s, s2, m]: g.one_shot = true; g.explosiveness = 1.0; g.emitting = true
	b.explosiveness = 0.9; c.explosiveness = 0.85
	e._eclairer(Color(1.0, 0.62, 0.30), 55.0 * t, 9.0 * r, Vector3(0, r * 0.45, 0)); e._bruler(r * 0.95, 0.05, 60.0, false)
	e._jouer("res://sons/ambience/Thunder_1.ogg", 4.0, 1.25, 30.0 + r * 5.0); e._jouer("res://sons/Weapons/Shotgun_01.ogg", 8.0, 0.42, 26.0 + r * 4.0); e._jouer("res://sons/barricade/Break_02.ogg", 0.0, 0.6, 12.0); return e

static func fumee(parent: Node, position: Vector3, duree := 20.0) -> Node3D:
	var e := _creer(parent, position, "fumee"); e._arret = duree; e._fin = duree + 9.0
	var g: GPUParticles3D = e._bouffee("fumee", 26, 8.0, 2.3, {"teinte": Color(0.085, 0.078, 0.072), "opacite": 0.85, "disparait": 0.3, "apparait": 0.07, "courbe": 0.7}, 2.6, 0.3, Vector3(0, 0.7, 0), 1.35); var x := g.process_material as ParticleProcessMaterial; x.gravity = Vector3(0.16, 0.04, 0.05); g.emitting = true; e._emet.append(g); return e

## Impact dans l'eau. position.y = surface de l'eau. force : 0,3 = caillou ou balle, 1 = corps, 2 = explosion.
static func eau(parent: Node, position: Vector3, force := 1.0) -> Node3D:
	var e := _creer(parent, position, "eau"); var f := clampf(force, 0.1, 3.0); e._fin = 5.0; var v := 3.4 * sqrt(f)
	var a: GPUParticles3D = e._gouttes(int(190 * clampf(f, 0.35, 2.0)), 1.5, 0.012 + 0.008 * f, v * 0.5, v, 17.0, 0.12 * f); var b: GPUParticles3D = e._gouttes(int(170 * clampf(f, 0.35, 2.0)), 1.1, 0.006 + 0.005 * f, v * 0.45, v * 0.8, 48.0, 0.28 * f)
	var c: GPUParticles3D = e._bouffee("fumee", 4, 1.0, 0.9 * f + 0.25, {"teinte": Color(0.72, 0.76, 0.78), "opacite": 0.14, "disparait": 0.1, "apparait": 0.06, "debut": 6.0, "fin": 50.0}, 1.5, 0.1 * f, Vector3(0, 0.35 * f, 0), v * 0.25); (c.process_material as ParticleProcessMaterial).gravity = Vector3(0, -2.5, 0)
	for g: GPUParticles3D in [a, b, c]: g.one_shot = true; g.explosiveness = 0.94; g.emitting = true
	var o := MeshInstance3D.new(); var q := PlaneMesh.new(); q.size = Vector2.ONE * (2.0 + 2.0 * f); o.mesh = q; o.position.y = 0.015; o.cast_shadow = SANS; e._onde = _mat("onde", {"graine": randf() * 40.0}); e._vie_onde = 2.2 + 0.8 * f; o.material_override = e._onde; e.add_child(o)
	e._jouer("res://sons/steps/Water_0%d.ogg" % randi_range(1, 3), 2.0 + 5.0 * minf(f, 1.5), lerpf(1.15, 0.6, minf(f / 2.0, 1.0)), 6.0 + 5.0 * f); return e

## À appeler au chargement : charge les textures et compile les shaders hors du jeu (évite l'à-coup du premier effet).
static func prechauffer(parent: Node, loin := Vector3(0, -60, 0)) -> void:
	for e: Node3D in [feu(parent, loin, 1.0, 0.1), explosion(parent, loin, 1.0), eau(parent, loin, 0.3)]:
		for c in e.get_children():
			if c is AudioStreamPlayer3D: (c as AudioStreamPlayer3D).stop()
		e.set("_fin", 1.0)

# ------------------------------------------------------------------ fabrique

static func _creer(parent: Node, p: Vector3, mode: String) -> Node3D:
	var e: Node3D = load(D + "effets_sol.gd").new(); e.name = "Effet_" + mode; e.set("_mode", mode); e.top_level = true; e.position = p; parent.add_child(e); return e

static func _mat(sh: String, par: Dictionary) -> ShaderMaterial:
	var m := ShaderMaterial.new(); m.shader = load(D + sh + ".gdshader"); for k: String in par: m.set_shader_parameter(k, par[k])
	return m

static func _courbe(pts: Array) -> CurveTexture:
	var c := Curve.new(); var h := 1.0
	for q: Vector2 in pts: h = maxf(h, q.y)
	c.max_value = h
	for q: Vector2 in pts: c.add_point(q)
	var t := CurveTexture.new(); t.curve = c; return t

func _base(n: int, vie: float, boite: float) -> GPUParticles3D:
	var g := GPUParticles3D.new(); g.amount = maxi(n, 1); g.lifetime = vie; g.local_coords = false; g.cast_shadow = SANS; g.layers = 1 << 10; g.fixed_fps = 0; g.interpolate = false; g.emitting = false; g.visibility_aabb = AABB(Vector3(-boite, -boite * 0.3, -boite), Vector3(boite * 2, boite * 2.3, boite * 2)); return g

func _jet_flammes(n: int, vie: float, taille: Vector2, emin: float, emax: float, r: float, points: PackedVector3Array, force: float) -> GPUParticles3D:
	var g := _base(n, vie, r + taille.y * 2.0); g.randomness = 0.7; g.sorting_offset = 0.3; var m := _mat("flammes", {"planche": load(D + "flammes.png"), "taille": taille, "force": force, "intensite": 0.0}); _flammes.append(m); var q := QuadMesh.new(); q.material = m; g.draw_pass_1 = q
	var x := ParticleProcessMaterial.new(); x.gravity = Vector3.ZERO; x.initial_velocity_max = 0.0; x.anim_offset_max = 1.0; x.scale_min = emin; x.scale_max = emax
	if points.size() > 0:
		var im := Image.create(points.size(), 1, false, Image.FORMAT_RGBF); var k := 0
		for p in points:
			if Vector2(p.x, p.z).length() <= r + 0.05: im.set_pixel(k, 0, Color(p.x, p.y, p.z)); k += 1
		x.emission_shape = ParticleProcessMaterial.EMISSION_SHAPE_POINTS; x.emission_point_texture = ImageTexture.create_from_image(im); x.emission_point_count = maxi(k, 1)
	else: x.emission_shape = ParticleProcessMaterial.EMISSION_SHAPE_RING; x.emission_ring_axis = Vector3.UP; x.emission_ring_radius = r; x.emission_ring_inner_radius = 0.0; x.emission_ring_height = 0.02
	g.process_material = x; add_child(g); g.emitting = true; return g

func _bouffee(planche: String, n: int, vie: float, taille: float, par: Dictionary, grossir: float, r: float, dy: Vector3, monte := 0.9) -> GPUParticles3D:
	var g := _base(n, vie, taille * grossir * 1.5 + 8.0); g.randomness = 0.25; g.draw_order = GPUParticles3D.DRAW_ORDER_VIEW_DEPTH; par["planche"] = load(D + planche + ".png"); var q := QuadMesh.new(); q.size = Vector2.ONE * taille; q.material = _mat("fumee", par); g.draw_pass_1 = q; g.position = dy
	var x := ParticleProcessMaterial.new(); x.emission_shape = ParticleProcessMaterial.EMISSION_SHAPE_SPHERE; x.emission_sphere_radius = maxf(r, 0.01); x.direction = Vector3.UP; x.spread = 16.0; x.initial_velocity_min = monte * 0.75; x.initial_velocity_max = monte * 1.3; x.gravity = Vector3(0.10, 0.06, 0.03); x.anim_offset_max = 1.0; x.scale_min = 0.8; x.scale_max = 1.2
	x.angle_min = -25.0; x.angle_max = 25.0; x.angular_velocity_min = -5.0; x.angular_velocity_max = 5.0; x.scale_curve = _courbe([Vector2(0, 0.62), Vector2(0.3, lerpf(0.62, grossir, 0.55)), Vector2(1, grossir)]); g.process_material = x; add_child(g); return g

func _traits(n: int, vie: float, large: float, long: float, vmin: float, vmax: float, ouv: float, grav: Vector3, force: float, turb: float, r: float, frein := 0.3) -> GPUParticles3D:
	var g := _base(n, vie, vmax * vie + 2.0); g.randomness = 0.6; g.transform_align = GPUParticles3D.TRANSFORM_ALIGN_Y_TO_VELOCITY; var q := QuadMesh.new(); q.size = Vector2(large, long); q.material = _mat("trait", {"force": force}); g.draw_pass_1 = q; g.position.y = 0.15
	var x := ParticleProcessMaterial.new(); x.emission_shape = ParticleProcessMaterial.EMISSION_SHAPE_SPHERE; x.emission_sphere_radius = maxf(r, 0.02); x.direction = Vector3.UP; x.spread = ouv; x.initial_velocity_min = vmin; x.initial_velocity_max = vmax; x.gravity = grav; x.damping_min = frein; x.damping_max = frein * 3.0; x.scale_min = 0.5; x.scale_max = 1.4; x.anim_offset_max = 1.0
	if turb > 0.5: x.turbulence_enabled = true; x.turbulence_noise_strength = turb; x.turbulence_noise_scale = 2.2; x.turbulence_influence_min = 0.05; x.turbulence_influence_max = 0.14
	g.process_material = x; add_child(g); return g

func _gouttes(n: int, vie: float, t: float, vmin: float, vmax: float, ouv: float, r: float) -> GPUParticles3D:
	var g := _base(n, vie, 6.0); g.randomness = 0.5; g.transform_align = GPUParticles3D.TRANSFORM_ALIGN_Y_TO_VELOCITY; var q := QuadMesh.new(); q.size = Vector2(t, t * 2.6); q.material = _mat("eclat", {}); g.draw_pass_1 = q
	var x := ParticleProcessMaterial.new(); x.emission_shape = ParticleProcessMaterial.EMISSION_SHAPE_RING; x.emission_ring_axis = Vector3.UP; x.emission_ring_radius = maxf(r, 0.03); x.emission_ring_inner_radius = maxf(r, 0.03) * 0.4; x.emission_ring_height = 0.02; x.direction = Vector3.UP; x.spread = ouv; x.initial_velocity_min = vmin; x.initial_velocity_max = vmax; x.gravity = Vector3(0, -9.8, 0); x.scale_min = 0.35; x.scale_max = 1.5; g.process_material = x; add_child(g); return g

## Mottes de terre et éclats projetés, qui retombent sous le sol.
func _mottes(n: int, r: float) -> GPUParticles3D:
	var g := _base(n, 2.6, r * 6.0); g.randomness = 0.3; g.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_ON; var s := SphereMesh.new(); s.radial_segments = 6; s.rings = 3; s.radius = 0.5; s.height = 0.8; var a := s.get_mesh_arrays(); var v: PackedVector3Array = a[Mesh.ARRAY_VERTEX]; var al := RandomNumberGenerator.new(); al.seed = 4; var f := FastNoiseLite.new(); f.frequency = 0.9
	for i in v.size(): v[i] *= 1.0 + f.get_noise_3dv(v[i] * 2.0) * 0.9
	a[Mesh.ARRAY_VERTEX] = v; var st := SurfaceTool.new(); st.create_from_arrays(a); st.deindex(); st.generate_normals(); var m := StandardMaterial3D.new(); m.albedo_color = Color(0.085, 0.065, 0.048); m.roughness = 0.95; st.set_material(m); g.draw_pass_1 = st.commit()
	var x := ParticleProcessMaterial.new(); x.emission_shape = ParticleProcessMaterial.EMISSION_SHAPE_SPHERE; x.emission_sphere_radius = r * 0.25; x.direction = Vector3.UP; x.spread = 62.0; x.initial_velocity_min = r * 1.1; x.initial_velocity_max = r * 3.2; x.gravity = Vector3(0, -9.8, 0); x.scale_min = 0.018 * sqrt(r); x.scale_max = 0.085 * sqrt(r); x.scale_curve = _courbe([Vector2(0, 1), Vector2(0.9, 1), Vector2(1, 0)])
	x.particle_flag_rotate_y = false; x.angle_min = -180; x.angle_max = 180; x.angular_velocity_min = -400; x.angular_velocity_max = 400; g.process_material = x; add_child(g); return g

func _eclairer(c: Color, force: float, portee: float, p: Vector3) -> void:
	_lampe = OmniLight3D.new(); _lampe.light_color = c; _lampe.light_energy = 0.0; _lampe.omni_range = portee; _lampe.omni_attenuation = 1.3; _lampe.light_size = 0.3; _lampe.shadow_enabled = true; _lampe.light_volumetric_fog_energy = 1.0; _lampe.position = p; _lampe.distance_fade_enabled = true; _lampe.distance_fade_begin = 90.0; _force = force; add_child(_lampe)

## Trace noire au sol. Elle survit à l'effet puis s'efface.
func _bruler(r: float, montee: float, reste: float, braises: bool) -> void:
	_trace = Decal.new(); _trace.cull_mask = 1; _trace.texture_albedo = load(D + "brulure.png"); _trace.size = Vector3(r * 2.0, maxf(1.0, r * 0.6), r * 2.0); _trace.normal_fade = 0.25; _trace.distance_fade_enabled = true; _trace.distance_fade_begin = 60.0; _trace.rotation.y = randf() * TAU; _trace.modulate.a = 0.0; _trace.top_level = true; get_parent().add_child(_trace); _trace.global_position = global_position; _trace.add_to_group("effet_traces")
	if braises: _trace.texture_emission = load(D + "braises.png"); _trace.emission_energy = 0.0
	var l := get_tree().get_nodes_in_group("effet_traces"); if l.size() > 10: l[0].queue_free()
	var t := _trace.create_tween(); t.tween_property(_trace, "modulate:a", 1.0, montee); t.tween_interval(reste); t.tween_property(_trace, "modulate:a", 0.0, 6.0); t.tween_callback(_trace.queue_free)

func _jouer(chemin: String, db: float, ton: float, portee: float, boucle := false) -> AudioStreamPlayer3D:
	if not ResourceLoader.exists(chemin): return null
	var s: AudioStream = load(chemin)
	if boucle:
		s = s.duplicate()
		if s is AudioStreamWAV:
			var w := s as AudioStreamWAV; w.loop_mode = AudioStreamWAV.LOOP_FORWARD; w.loop_begin = 0; w.loop_end = int(w.get_length() * w.mix_rate)
		elif "loop" in s: s.set("loop", true)
	var j := AudioStreamPlayer3D.new(); j.stream = s; j.volume_db = db; j.pitch_scale = ton; j.unit_size = portee; j.max_distance = portee * 12.0; if AudioServer.get_bus_index("Son") >= 0: j.bus = &"Son"
	add_child(j); j.play(); return j

# ------------------------------------------------------------------ vie

func _process(dt: float) -> void:
	_age += dt; _h += dt
	if _age > _arret:
		for g in _emet: g.emitting = false
	if _mode == "feu":
		var k := smoothstep(0.0, 0.25, _age) * (1.0 - smoothstep(_arret, _arret + 1.3, _age)); var v := 1.0 + 0.13 * sin(_h * 15.3) + 0.11 * sin(_h * 26.1 + 1.0) + 0.10 * sin(_h * 6.7 + 2.0)
		for m in _flammes: m.set_shader_parameter("intensite", k)
		_lampe.light_energy = (_force + _force * 1.3 * exp(-_age * 4.0)) * k * v; _lampe.position.x = 0.12 * sin(_h * 9.1); _lampe.position.z = 0.12 * cos(_h * 8.3); _lampe.visible = k > 0.01
		if is_instance_valid(_trace): _trace.emission_energy = (2.0 + 1.2 * sin(_h * 5.0) * sin(_h * 3.1)) * smoothstep(0.5, 3.0, _age) * (1.0 - smoothstep(_arret + 1.0, _arret + 5.5, _age))
		if _son: _son.volume_db = _son_db + linear_to_db(maxf(0.001, k))
	elif _mode == "explosion":
		var k := 1.0 if _age < 0.05 else exp(-(_age - 0.05) * 5.5) + 0.16 * exp(-_age * 1.8); _lampe.light_energy = _force * k; _lampe.light_color = Color(1.0, lerpf(0.72, 0.40, smoothstep(0.0, 0.5, _age)), lerpf(0.42, 0.10, smoothstep(0.0, 0.5, _age))); _lampe.visible = _age < 2.5
	if _onde: _onde.set_shader_parameter("avance", clampf(_age / _vie_onde, 0.0, 1.0))
	if _age > _fin: queue_free()
