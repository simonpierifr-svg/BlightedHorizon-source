class_name EffetsTir
extends Node3D
## Impacts, fumée, douilles, traceurs. Tout est en réserve tournante : rien n'est créé en rafale.

const T := "res://joueur/textures/"
const MAX_DECALQUES := 60
const MAX_DOUILLES := 28

var _decalques: Array[Decal] = []
var _i_dec := 0
var _reserve: Dictionary = {}   # genre -> {liste, i}
var _douilles: Array[RigidBody3D] = []
var _i_dou := 0
var _tex: Dictionary = {}
var _traceur: MeshInstance3D
var _traceur_v := Vector3.ZERO
var _traceur_t := 0.0
var _tinte: AudioStream

## Réglages de chaque matière : couleur de poussière, débris, étincelles, décalque, taille, son
const MATIERES := {
	"terre": {"d": "terre", "taille": 0.20, "c": Color(0.23, 0.17, 0.11), "eclat": Color(0.10, 0.07, 0.045), "n": 12, "etincelles": 0, "son": "steps/Grass", "ton": 0.7},
	"boue": {"d": "terre", "taille": 0.22, "c": Color(0.13, 0.095, 0.065), "eclat": Color(0.06, 0.045, 0.03), "n": 14, "etincelles": 0, "son": "steps/Water", "ton": 0.8},
	"bois": {"d": "bois", "taille": 0.10, "c": Color(0.42, 0.33, 0.23), "eclat": Color(0.46, 0.31, 0.17), "n": 12, "etincelles": 0, "son": "Weapons/HitWood", "ton": 1.0},
	"pierre": {"d": "pierre", "taille": 0.15, "c": Color(0.52, 0.50, 0.47), "eclat": Color(0.35, 0.34, 0.32), "n": 12, "etincelles": 5, "son": "steps/Stone", "ton": 1.25},
	"metal": {"d": "metal", "taille": 0.075, "c": Color(0.32, 0.31, 0.30), "eclat": Color(0.25, 0.24, 0.23), "n": 3, "etincelles": 22, "son": "barricade/Hammer", "ton": 1.5},
	"eau": {"d": "", "taille": 0.0, "c": Color(0.62, 0.67, 0.70), "eclat": Color(0.70, 0.75, 0.78), "n": 20, "etincelles": 0, "son": "steps/Water", "ton": 1.1},
}

func _ready() -> void:
	top_level = true
	global_transform = Transform3D.IDENTITY
	for m: String in ["terre", "bois", "pierre", "metal"]: _tex[m] = [load(T + "impact_%s.png" % m), load(T + "impact_%s_n.png" % m)]
	for i in 7: _ajoute("poussiere", _particules_fumee(9, 0.9, 0.16, 0.65, 1.3))
	for i in 7: _ajoute("eclats", _particules_eclats())
	for i in 5: _ajoute("etincelles", _particules_etincelles())
	for i in 4: _ajoute("fumee", _particules_fumee(7, 1.5, 0.10, 0.55, 0.9))
	_traceur = MeshInstance3D.new(); var b := BoxMesh.new(); b.size = Vector3(0.014, 0.014, 3.2); _traceur.mesh = b
	var m := StandardMaterial3D.new(); m.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED; m.albedo_color = Color(1.0, 0.62, 0.28); m.emission_enabled = true; m.emission = Color(1.0, 0.55, 0.2); m.emission_energy_multiplier = 7.0; m.blend_mode = BaseMaterial3D.BLEND_MODE_ADD
	_traceur.material_override = m; _traceur.visible = false; _traceur.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF; add_child(_traceur)
	_tinte = SonsJoueur.lot("Weapons/Empty", 0.2)

func _ajoute(genre: String, n: GPUParticles3D) -> void:
	if not _reserve.has(genre): _reserve[genre] = {"l": [], "i": 0}
	_reserve[genre].l.append(n); add_child(n)

func _prend(genre: String) -> GPUParticles3D:
	var r: Dictionary = _reserve[genre]; r.i = (r.i + 1) % r.l.size(); return r.l[r.i]

func _materiau_fumee() -> StandardMaterial3D:
	var m := StandardMaterial3D.new(); m.albedo_texture = load(T + "fumee.png"); m.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	m.vertex_color_use_as_albedo = true; m.billboard_mode = BaseMaterial3D.BILLBOARD_PARTICLES; m.billboard_keep_scale = true
	m.particles_anim_h_frames = 2; m.particles_anim_v_frames = 2; m.particles_anim_loop = false
	m.shading_mode = BaseMaterial3D.SHADING_MODE_PER_VERTEX; m.roughness = 1.0; m.metallic_specular = 0.0
	m.proximity_fade_enabled = true; m.proximity_fade_distance = 0.25; m.cull_mode = BaseMaterial3D.CULL_DISABLED
	return m

func _courbe(pts: Array) -> CurveTexture:
	var c := Curve.new(); c.max_value = 3.0
	for p: Vector2 in pts: c.add_point(p)
	var t := CurveTexture.new(); t.curve = c; return t

func _degrade(cols: Array, off: PackedFloat32Array) -> GradientTexture1D:
	var g := Gradient.new(); g.offsets = off; g.colors = PackedColorArray(cols); var t := GradientTexture1D.new(); t.gradient = g; return t

func _particules_fumee(n: int, vie: float, t0: float, vit: float, gonfle: float) -> GPUParticles3D:
	var p := GPUParticles3D.new(); p.amount = n; p.lifetime = vie; p.one_shot = true; p.explosiveness = 0.92; p.emitting = false; p.local_coords = false
	var q := QuadMesh.new(); q.size = Vector2.ONE; q.material = _materiau_fumee(); p.draw_pass_1 = q
	var m := ParticleProcessMaterial.new(); m.direction = Vector3(0, 0, 1); m.spread = 32.0; m.initial_velocity_min = vit * 0.3; m.initial_velocity_max = vit * 1.6
	m.gravity = Vector3(0.12, 0.18, 0.05); m.damping_min = 1.2; m.damping_max = 2.4; m.scale_min = t0; m.scale_max = t0 * 2.0
	m.scale_curve = _courbe([Vector2(0, 0.45), Vector2(0.25, 1.0 + gonfle * 0.5), Vector2(1, 1.0 + gonfle)])
	m.angle_min = -180; m.angle_max = 180; m.angular_velocity_min = -25; m.angular_velocity_max = 25; m.anim_offset_max = 1.0
	m.color_ramp = _degrade([Color(1, 1, 1, 0.0), Color(1, 1, 1, 0.75), Color(1, 1, 1, 0.3), Color(1, 1, 1, 0)], [0.0, 0.05, 0.4, 1.0])
	p.process_material = m; p.visibility_aabb = AABB(Vector3(-3, -3, -3), Vector3(6, 6, 6)); p.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF; return p

func _particules_eclats() -> GPUParticles3D:
	var p := GPUParticles3D.new(); p.amount = 12; p.lifetime = 0.9; p.one_shot = true; p.explosiveness = 1.0; p.emitting = false; p.local_coords = false
	var b := PrismMesh.new(); b.size = Vector3(0.012, 0.03, 0.007); var mb := StandardMaterial3D.new(); mb.vertex_color_use_as_albedo = true; mb.roughness = 0.9; b.material = mb; p.draw_pass_1 = b
	var m := ParticleProcessMaterial.new(); m.direction = Vector3(0, 0, 1); m.spread = 48.0; m.initial_velocity_min = 1.4; m.initial_velocity_max = 5.5; m.gravity = Vector3(0, -9.8, 0)
	m.angle_min = -180; m.angle_max = 180; m.scale_min = 0.35; m.scale_max = 1.3; m.particle_flag_rotate_y = false; m.particle_flag_align_y = true
	m.scale_curve = _courbe([Vector2(0, 1), Vector2(0.85, 1), Vector2(1, 0)]); p.process_material = m; p.visibility_aabb = AABB(Vector3(-4, -4, -4), Vector3(8, 8, 8)); return p

func _particules_etincelles() -> GPUParticles3D:
	var p := GPUParticles3D.new(); p.amount = 22; p.lifetime = 0.42; p.one_shot = true; p.explosiveness = 1.0; p.emitting = false; p.local_coords = false
	var b := BoxMesh.new(); b.size = Vector3(0.004, 0.075, 0.004); var mb := StandardMaterial3D.new(); mb.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED; mb.vertex_color_use_as_albedo = true; mb.emission_enabled = true; mb.emission = Color(1.0, 0.5, 0.15); mb.emission_energy_multiplier = 9.0; b.material = mb; p.draw_pass_1 = b
	var m := ParticleProcessMaterial.new(); m.direction = Vector3(0, 0, 1); m.spread = 62.0; m.initial_velocity_min = 2.0; m.initial_velocity_max = 9.0; m.gravity = Vector3(0, -9.8, 0); m.particle_flag_align_y = true
	m.scale_min = 0.3; m.scale_max = 1.2; m.scale_curve = _courbe([Vector2(0, 1), Vector2(1, 0)]); m.color = Color(1.0, 0.75, 0.4); p.process_material = m; p.visibility_aabb = AABB(Vector3(-4, -4, -4), Vector3(8, 8, 8)); return p

static func _vers(n: Vector3) -> Basis:
	return Basis.looking_at(-n, Vector3.UP if absf(n.y) < 0.98 else Vector3.RIGHT)  # +Z suit la normale

func _lance(genre: String, p: Vector3, n: Vector3, c := Color.WHITE, part := 1.0) -> void:
	var e := _prend(genre); e.global_transform = Transform3D(_vers(n), p); (e.process_material as ParticleProcessMaterial).color = c; e.amount_ratio = clampf(part, 0.05, 1.0); e.restart()

func impact(p: Vector3, n: Vector3, matiere: String, corps: Node3D, leger := false) -> void:
	var r: Dictionary = MATIERES.get({"verre": "pierre", "tuile": "pierre", "beton": "pierre", "plastique": "bois", "carton": "terre", "tissu": "terre", "sable": "terre"}.get(matiere, matiere), MATIERES["terre"])
	_lance("poussiere", p + n * 0.03, n, Color(r.c, 0.55 if leger else 0.8), 0.5 if leger else 1.0)
	if not leger or randf() < 0.35: _lance("eclats", p + n * 0.02, n, r.eclat, float(r.n) / 20.0)
	if r.etincelles > 0: _lance("etincelles", p + n * 0.01, n, Color(1.0, 0.75, 0.4), float(r.etincelles) / 22.0)
	if not leger or randf() < 0.3: SonsJoueur.en_place(self, r.son, p, -4.0, float(r.ton), 45.0)
	if r.d != "" and is_instance_valid(corps): _decalque(p, n, r, corps)

func _decalque(p: Vector3, n: Vector3, r: Dictionary, corps: Node3D) -> void:
	var d: Decal
	if _decalques.size() < MAX_DECALQUES: d = Decal.new(); _decalques.append(d)
	else:
		_i_dec = (_i_dec + 1) % MAX_DECALQUES; d = _decalques[_i_dec]
		if not is_instance_valid(d): d = Decal.new(); _decalques[_i_dec] = d
		elif d.get_parent(): d.get_parent().remove_child(d)
	var t: float = r.taille * randf_range(0.8, 1.25)
	d.size = Vector3(t, 0.12, t); d.texture_albedo = _tex[r.d][0]; d.texture_normal = _tex[r.d][1]; d.normal_fade = 0.35; d.upper_fade = 0.1; d.lower_fade = 0.1
	d.distance_fade_enabled = true; d.distance_fade_begin = 28.0; d.distance_fade_length = 8.0; d.cull_mask = 1
	corps.add_child(d)
	var y := n; var x := y.cross(Vector3.FORWARD if absf(y.z) < 0.9 else Vector3.RIGHT).normalized().rotated(y, randf() * TAU)
	d.global_transform = Transform3D(Basis(x, y, x.cross(y)), p)

func fumee_canon(p: Vector3, d: Vector3, force := 1.0) -> void:
	_lance("fumee", p, d, Color(0.62, 0.62, 0.64, 0.20 * force), clampf(force, 0.4, 1.0))

## Traceur rare : un trait lumineux qui file vers le point touché.
func traceur(de: Vector3, a: Vector3) -> void:
	var v := a - de
	if v.length() < 9.0: return
	_traceur.global_transform = Transform3D(Basis.looking_at(v.normalized(), Vector3.UP if absf(v.normalized().y) < 0.99 else Vector3.RIGHT), de + v.normalized() * 3.0)
	_traceur_v = v.normalized() * 340.0; _traceur_t = (v.length() - 4.5) / 340.0; _traceur.visible = true

func _process(dt: float) -> void:
	if _traceur.visible:
		_traceur_t -= dt; _traceur.global_position += _traceur_v * dt
		if _traceur_t <= 0.0: _traceur.visible = false

## Objet éjecté (douille, cartouche, chargeur) qui retombe pour de vrai.
func ejecter(maille: Mesh, tr: Transform3D, v: Vector3, taille: Vector3, masse := 0.012) -> void:
	var c: RigidBody3D
	if _douilles.size() < MAX_DOUILLES:
		c = RigidBody3D.new(); c.collision_layer = 0; c.collision_mask = 1; c.contact_monitor = true; c.max_contacts_reported = 1; c.continuous_cd = true
		var f := CollisionShape3D.new(); f.shape = BoxShape3D.new(); c.add_child(f); c.add_child(MeshInstance3D.new()); add_child(c); _douilles.append(c)
		var pm := PhysicsMaterial.new(); pm.bounce = 0.35; pm.friction = 0.7; c.physics_material_override = pm
		c.body_entered.connect(_tintement.bind(c))
	else: _i_dou = (_i_dou + 1) % MAX_DOUILLES; c = _douilles[_i_dou]
	(c.get_child(0) as CollisionShape3D).shape.size = taille; (c.get_child(1) as MeshInstance3D).mesh = maille
	c.mass = masse; c.global_transform = tr; c.linear_velocity = v; c.angular_velocity = Vector3(randf_range(-22, 22), randf_range(-22, 22), randf_range(-12, 12)); c.sleeping = false; c.set_meta("son", 2 if masse < 0.1 else 1)

func _tintement(_autre: Node, c: RigidBody3D) -> void:
	var k: int = c.get_meta("son", 0)
	if k <= 0 or c.linear_velocity.length() < 0.7 or _tinte == null: return
	c.set_meta("son", k - 1)
	SonsJoueur.en_place(self, "Weapons/Empty", c.global_position, -14.0, 2.6 if c.mass < 0.1 else 0.8, 12.0)
