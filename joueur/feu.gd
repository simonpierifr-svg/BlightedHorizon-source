class_name FeuAuSol
extends Node3D
## Nappe de flammes laissée par un cocktail : 6 s, blesse les infectés et le joueur qui s'y trouvent.

const DUREE := 6.0
const RAYON := 2.1
const T := "res://joueur/textures/"
const CADENCE := 0.5          ## un coup de chaleur toutes les demi-secondes
const DEGATS_INFECTE := 17.0
const DEGATS_JOUEUR := 6.0

var age := 0.0
var touches := 0              ## nombre de blessures données (pour les essais)
var _coup := 0.15

static var _sons: Dictionary = {}

static func son(nom: String) -> AudioStreamWAV:
	if not _sons.has(nom): _sons[nom] = load("res://joueur/sons/%s.wav" % nom)
	return _sons[nom]

static func vider() -> void: _sons.clear()

## Son unique placé dans le monde.
static func bruit(parent: Node, nom: String, p: Vector3, db := 0.0, ton := 1.0) -> void:
	if not parent.is_inside_tree(): return
	var j := AudioStreamPlayer3D.new(); j.stream = son(nom); j.volume_db = db; j.pitch_scale = ton; j.unit_size = 7.0; j.max_distance = 70.0; j.bus = SonsJoueur.bus(); parent.add_child(j); j.global_position = p; j.finished.connect(j.queue_free); j.play()

static func allumer(parent: Node, p: Vector3) -> FeuAuSol:
	var f := FeuAuSol.new(); f.name = "Feu"; f.top_level = true; f.position = p; parent.add_child(f); return f

static func _rampe(cols: Array, off: Array) -> GradientTexture1D:
	var g := Gradient.new(); g.offsets = PackedFloat32Array(off); g.colors = PackedColorArray(cols); var t := GradientTexture1D.new(); t.gradient = g; return t

static func _courbe(pts: Array) -> CurveTexture:
	var c := Curve.new()
	for q: Vector2 in pts: c.add_point(q)
	var t := CurveTexture.new(); t.curve = c; return t

## Flammes : images animées calculées par outils/feu.py. echelle = hauteur moyenne en mètres.
static func flammes(n: int, vie: float, echelle: float) -> GPUParticles3D:
	var p := GPUParticles3D.new(); p.amount = n; p.lifetime = vie; p.randomness = 0.4; p.local_coords = false; p.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF; p.fixed_fps = 30
	var q := QuadMesh.new(); q.size = Vector2(0.95, 1.0); q.center_offset = Vector3(0, 0.44, 0); var m := StandardMaterial3D.new()
	m.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED; m.blend_mode = BaseMaterial3D.BLEND_MODE_ADD; m.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA; m.albedo_texture = load(T + "flammes.png"); m.albedo_color = Color(2.05, 2.15, 0.65); m.vertex_color_use_as_albedo = true
	m.billboard_mode = BaseMaterial3D.BILLBOARD_PARTICLES; m.billboard_keep_scale = true; m.particles_anim_h_frames = 4; m.particles_anim_v_frames = 4; m.particles_anim_loop = true; m.proximity_fade_enabled = true; m.proximity_fade_distance = 0.12; m.cull_mode = BaseMaterial3D.CULL_DISABLED
	q.material = m; p.draw_pass_1 = q
	var x := ParticleProcessMaterial.new(); x.direction = Vector3.UP; x.spread = 8.0; x.initial_velocity_min = 0.10 * echelle; x.initial_velocity_max = 0.35 * echelle; x.gravity = Vector3(0.10, 0.5 * echelle, 0.04); x.scale_min = echelle * 0.6; x.scale_max = echelle * 1.35
	x.angle_min = -7.0; x.angle_max = 7.0; x.anim_speed_min = 0.9; x.anim_speed_max = 1.5; x.anim_offset_max = 1.0; x.scale_curve = _courbe([Vector2(0, 0.35), Vector2(0.25, 1.0), Vector2(1, 0.7)])
	x.color_ramp = _rampe([Color(1, 1, 1, 0), Color(1, 1, 1, 0.85), Color(1, 0.92, 0.8, 0.55), Color(1, 0.75, 0.5, 0)], [0.0, 0.18, 0.6, 1.0]); p.process_material = x; return p

func _ready() -> void:
	var sol := _sol(global_position, 0.6, 4.0); if sol.is_empty(): sol = {"position": global_position, "normal": Vector3.UP}
	global_position = sol.position
	# la nappe épouse le sol : les flammes naissent sur des points trouvés par rayons, dans le rayon et sans traverser les murs
	var pts := PackedVector3Array([Vector3.ZERO]); var centre := global_position + Vector3.UP * 0.35
	for i in 46:
		var a := i * 2.39996; var r := RAYON * sqrt((i + 0.5) / 46.0) * randf_range(0.85, 1.05); var q := global_position + Vector3(cos(a) * r, 0, sin(a) * r)
		var e := get_world_3d().direct_space_state
		if not e.intersect_ray(PhysicsRayQueryParameters3D.create(centre, q + Vector3.UP * 0.35, 1)).is_empty(): continue
		var h := _sol(q, 0.7, 1.4); if not h.is_empty() and h.normal.y > 0.5: pts.append(h.position - global_position)
	preload("res://effets_jeu/effets_sol.gd").feu(get_parent(), global_position, RAYON, DUREE, pts)   # image, lumière, son et trace au sol

func _sol(p: Vector3, haut: float, bas: float) -> Dictionary:
	return get_world_3d().direct_space_state.intersect_ray(PhysicsRayQueryParameters3D.create(p + Vector3.UP * haut, p + Vector3.DOWN * bas, 1))

func rayon_actuel() -> float: return RAYON * smoothstep(-0.15, 0.55, age)

func _physics_process(dt: float) -> void:
	age += dt
	if age > DUREE: return
	_coup -= dt
	if _coup > 0.0: return
	_coup += CADENCE
	if Casse.moi: Casse.moi.bruler(global_position, RAYON, 12.0)
	for g: String in ["infectes", "futs"]:
		for n in get_tree().get_nodes_in_group(g): _bruler(n as Node3D, DEGATS_INFECTE)
	for n in get_tree().get_nodes_in_group("joueur"): _bruler(n as Node3D, DEGATS_JOUEUR)

func _bruler(n: Node3D, d: float) -> void:
	if n == null or not n.has_method("toucher"): return
	var v := n.global_position - global_position
	if Vector2(v.x, v.z).length() > rayon_actuel() + 0.25 or v.y < -1.2 or v.y > 1.5: return
	var h := get_world_3d().direct_space_state.intersect_ray(PhysicsRayQueryParameters3D.create(global_position + Vector3.UP * 0.5, n.global_position + Vector3.UP * 0.6, 1))
	if not h.is_empty() and h.collider != n: return   # un mur protège
	var dir := Vector3(v.x, 0, v.z).normalized() if Vector2(v.x, v.z).length() > 0.1 else Vector3.FORWARD
	touches += 1; n.call("toucher", d, n.global_position + Vector3.UP * 0.7, dir, "", 0.0)

func _process(_dt: float) -> void:
	if age > DUREE + 3.0: queue_free()
