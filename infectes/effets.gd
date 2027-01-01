extends Node3D
## Sang, taches au sol et sons, mis en commun pour tous les infectés (nombre borné, rien n'est créé en plein combat).
const NB_GERBES := 6
const NB_TACHES := 48
const NB_SONS := 10
const COUCHE_INFECTES := 1 << 9 ## couche visuelle des infectés : les décalques ne se projettent pas dessus
const FAMILLES := {"Moan": 4, "MoanB": 3, "MoanC": 5, "Ghoul": 8, "Growl": 16}

static var _unique: Node3D
var _gerbes: Array[Node3D] = []
var _ig := 0
var _taches: Array[Decal] = []
var _it := 0
var _sons: Array[AudioStreamPlayer3D] = []
var _is := 0
var _voix_jusqu := PackedFloat64Array([0, 0, 0])
var _prochaine_voix := 0.0
var _banque := {}
var _tex := {}
var _attente: Array = []
var _temps := 0.0

static func de(n: Node) -> Node3D:
	if not is_instance_valid(_unique):
		_unique = (load("res://infectes/effets.gd") as GDScript).new(); _unique.name = "EffetsInfectes"
		var hote: Node = n.get_tree().current_scene if n.get_tree().current_scene else n.get_tree().root
		hote.add_child.call_deferred(_unique)
	return _unique

func _ready() -> void:
	top_level = true
	for g: String in ["jet", "gouttes", "flaque"]: _tex[g] = [load("res://infectes/textures/sang_%s.png" % g), load("res://infectes/textures/sang_%s_n.png" % g)]
	for i in NB_GERBES: _gerbes.append(_creer_gerbe())
	for i in NB_TACHES:
		var d := Decal.new(); d.visible = false; d.cull_mask = 0xFFBFF & ~COUCHE_INFECTES; d.upper_fade = 0.2; d.lower_fade = 0.2
		d.distance_fade_enabled = true; d.distance_fade_begin = 32.0; d.distance_fade_length = 8.0; d.texture_orm = load("res://infectes/textures/sang_orm.png")
		add_child(d); _taches.append(d)
	for i in NB_SONS:
		var s := AudioStreamPlayer3D.new(); s.max_distance = 45.0; s.unit_size = 4.0; s.max_polyphony = 1; add_child(s); _sons.append(s)
	for fam: String in FAMILLES: _charger("infected", fam, FAMILLES[fam])
	_charger("gore", "Splat", 8); _charger("steps", "Grass", 6); _charger("steps", "Stone", 6); _charger("steps", "Water", 3)

func _charger(dossier: String, fam: String, n: int) -> void:
	_banque[fam] = []
	for i in range(1, n + 1):
		var c := "res://sons/%s/%s_%02d.ogg" % [dossier, fam, i]
		if ResourceLoader.exists(c): _banque[fam].append(load(c))

func _creer_gerbe() -> Node3D:
	var n := Node3D.new(); add_child(n)
	# gouttelettes étirées
	var g := GPUParticles3D.new(); g.amount = 26; g.lifetime = 0.65; g.one_shot = true; g.explosiveness = 0.96; g.emitting = false; g.fixed_fps = 0; g.local_coords = false
	g.transform_align = GPUParticles3D.TRANSFORM_ALIGN_Y_TO_VELOCITY; g.visibility_aabb = AABB(Vector3(-3, -3, -3), Vector3(6, 6, 6))
	var m := ParticleProcessMaterial.new(); m.direction = Vector3(0, 0, -1); m.spread = 24.0; m.initial_velocity_min = 1.2; m.initial_velocity_max = 5.2; m.gravity = Vector3(0, -9.8, 0); m.damping_min = 0.5; m.damping_max = 2.0
	m.scale_min = 0.35; m.scale_max = 1.3; m.emission_shape = ParticleProcessMaterial.EMISSION_SHAPE_SPHERE; m.emission_sphere_radius = 0.02
	var ct := CurveTexture.new(); var cu := Curve.new(); cu.add_point(Vector2(0, 1)); cu.add_point(Vector2(0.7, 0.8)); cu.add_point(Vector2(1, 0)); ct.curve = cu; m.scale_curve = ct
	g.process_material = m
	var q := SphereMesh.new(); q.radius = 0.0065; q.height = 0.040; q.radial_segments = 6; q.rings = 3
	var ma := StandardMaterial3D.new(); ma.albedo_color = Color(0.17, 0.012, 0.01); ma.roughness = 0.12; q.material = ma; g.draw_pass_1 = q; n.add_child(g)
	# nuage fin et bref
	var b := GPUParticles3D.new(); b.amount = 9; b.lifetime = 0.32; b.one_shot = true; b.explosiveness = 1.0; b.emitting = false; b.fixed_fps = 0; b.local_coords = false; b.visibility_aabb = g.visibility_aabb
	var mb := ParticleProcessMaterial.new(); mb.direction = Vector3(0, 0, -1); mb.spread = 30.0; mb.initial_velocity_min = 0.5; mb.initial_velocity_max = 2.4; mb.gravity = Vector3(0, -3.0, 0); mb.damping_min = 3.0; mb.damping_max = 6.0; mb.angle_min = -180; mb.angle_max = 180; mb.scale_min = 0.6; mb.scale_max = 1.5; mb.anim_offset_min = 0.0; mb.anim_offset_max = 1.0
	var cs := CurveTexture.new(); var c2 := Curve.new(); c2.add_point(Vector2(0, 0.35)); c2.add_point(Vector2(1, 1)); cs.curve = c2; mb.scale_curve = cs
	var gt := GradientTexture1D.new(); var gr := Gradient.new(); gr.set_color(0, Color(1, 1, 1, 0.75)); gr.set_color(1, Color(1, 1, 1, 0)); gt.gradient = gr; mb.color_ramp = gt
	b.process_material = mb
	var qb := QuadMesh.new(); qb.size = Vector2(0.17, 0.17); var mm := StandardMaterial3D.new(); mm.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA; mm.billboard_mode = BaseMaterial3D.BILLBOARD_PARTICLES; mm.particles_anim_h_frames = 4; mm.particles_anim_v_frames = 1; mm.vertex_color_use_as_albedo = true
	mm.albedo_color = Color(0.13, 0.010, 0.008, 0.8); mm.albedo_texture = load("res://infectes/textures/gerbe.png"); mm.roughness = 1.0; mm.metallic_specular = 0.0; mm.specular_mode = BaseMaterial3D.SPECULAR_DISABLED; qb.material = mm; b.draw_pass_1 = qb; n.add_child(b)
	return n

## Gerbe au point touché : large dans le sens de la balle, plus fine vers le tireur.
func gerbe(point: Vector3, direction: Vector3, force: float) -> void:
	if not is_inside_tree(): return
	var dir := direction.normalized() if direction.length() > 0.01 else Vector3.DOWN
	for s: float in [1.0, -1.0]:
		var n := _gerbes[_ig]; _ig = (_ig + 1) % NB_GERBES
		var v := dir * s + Vector3.UP * 0.22
		n.global_transform = Transform3D(Basis.looking_at(v, Vector3.RIGHT if absf(v.normalized().y) > 0.95 else Vector3.UP), point + dir * s * 0.05)
		n.visible = true; n.set_meta("fin", _temps + 0.8)
		for p: GPUParticles3D in n.get_children():
			p.amount_ratio = clampf((0.45 if s < 0 else 1.0) * (0.55 + force * 0.05), 0.2, 1.0); p.restart()
	# retombée : tache projetée derrière et goutte sous la plaie
	_attente.append([_temps + 0.10, point, (dir + Vector3.DOWN * randf_range(0.25, 0.7)).normalized(), 3.6, "jet"])
	_attente.append([_temps + 0.38, point + Vector3(randf_range(-0.12, 0.12), 0, randf_range(-0.12, 0.12)), Vector3.DOWN, 2.6, "gouttes"])

func flaque(point: Vector3, taille: float) -> void: _poser(point + Vector3.UP * 0.4, Vector3.DOWN, 1.2, "flaque", taille, 9.0)

func _poser(de_: Vector3, dir: Vector3, portee: float, genre: String, taille := 0.0, croissance := 0.0) -> void:
	if not is_inside_tree(): return
	var r := get_world_3d().direct_space_state.intersect_ray(PhysicsRayQueryParameters3D.create(de_, de_ + dir * portee, 1))
	if r.is_empty(): return
	var d := _taches[_it]; _it = (_it + 1) % NB_TACHES
	var n: Vector3 = r.normal; var t := taille if taille > 0.0 else (randf_range(0.6, 1.0) if genre == "jet" else randf_range(0.22, 0.42))
	var av := dir - n * dir.dot(n)
	if genre != "jet" or av.length() < 0.1:
		av = Vector3(randf() - 0.5, randf() - 0.5, randf() - 0.5); av -= n * av.dot(n)
	av = av.normalized() if av.length() > 0.001 else n.cross(Vector3(0.3, 0.5, 0.8)).normalized() # l'axe +x de la tache suit le jet
	d.global_transform = Transform3D(Basis(av, n, av.cross(n)).orthonormalized(), r.position)
	d.size = Vector3(t, 0.24, t * (0.75 if genre == "jet" else 1.0))
	d.texture_albedo = _tex[genre][0]; d.texture_normal = _tex[genre][1]
	d.modulate = Color(0.55, 0.5, 0.5); d.visible = true
	if croissance > 0.0:
		var f := d.size; d.size = Vector3(f.x * 0.25, f.y, f.z * 0.25)
		d.create_tween().tween_property(d, "size", f, croissance).set_ease(Tween.EASE_OUT).set_trans(Tween.TRANS_CUBIC)

func _physics_process(dt: float) -> void:
	_temps += dt
	for g in _gerbes: # hors de l'image, Godot gèle les particules : on cache la gerbe pour qu'elle ne rejoue pas plus tard
		if g.visible and _temps > float(g.get_meta("fin", 0.0)): g.visible = false
	while _attente.size() > 24: _attente.pop_front()
	for i in range(_attente.size() - 1, -1, -1):
		var a: Array = _attente[i]
		if _temps >= a[0]: _attente.remove_at(i); _poser(a[1], a[2], a[3], a[4])

## Son ponctuel (pas, impact).
func bruit(fam: String, point: Vector3, volume := 0.0, hauteur := 1.0, seulement: Array = []) -> void:
	var l: Array = _banque.get(fam, [])
	if l.is_empty() or DisplayServer.get_name() == "headless": return
	var s := _sons[_is]; _is = (_is + 1) % NB_SONS
	s.stream = l[seulement.pick_random() - 1] if not seulement.is_empty() else l.pick_random()
	s.global_position = point; s.volume_db = volume; s.pitch_scale = hauteur * randf_range(0.93, 1.07); s.play()

## Réserve une voix : trois à la fois au plus, jamais deux départs collés (urgent passe devant ce délai). Rend le son, ou null.
func voix(familles: Array, urgent := false) -> AudioStream:
	if _temps < _prochaine_voix and not urgent: return null
	for i in 3:
		if _temps >= _voix_jusqu[i]:
			var l: Array = _banque.get(familles.pick_random(), [])
			if l.is_empty(): return null
			var s: AudioStream = l.pick_random()
			_voix_jusqu[i] = _temps + s.get_length() * 0.8; _prochaine_voix = _temps + randf_range(0.35, 0.9)
			return s
	return null
