class_name RadioCamp
extends ObjetMission
## Poste de campagne construit en pièces simples : coffre, façade, cadran, boutons, combiné, antenne.

var _cadran: StandardMaterial3D
var _lampe: OmniLight3D
var _souffle: AudioStreamPlayer3D
var allumee: bool = false

static func poste() -> RadioCamp:
	var r := RadioCamp.new()
	r.a_prendre = false
	r.collision_layer = (1 << 4) | 1
	r.collision_mask = 0
	r._monter()
	return r

func _mat(c: Color, rugueux: float, metal: float) -> StandardMaterial3D:
	var m := StandardMaterial3D.new()
	m.albedo_color = c
	m.roughness = rugueux
	m.metallic = metal
	var n := FastNoiseLite.new()
	n.frequency = 0.03
	var t := NoiseTexture2D.new()
	t.noise = n
	t.width = 256
	t.height = 256
	t.seamless = true
	var g := Gradient.new()
	g.set_color(0, Color(0.72, 0.66, 0.58))
	g.set_color(1, Color.WHITE)
	t.color_ramp = g
	m.albedo_texture = t
	m.uv1_triplanar = true
	m.uv1_scale = Vector3.ONE * 3.0
	return m

func _piece(mesh: Mesh, m: Material, p: Vector3, rot: Vector3 = Vector3.ZERO) -> MeshInstance3D:
	var i := MeshInstance3D.new()
	i.mesh = mesh
	i.material_override = m
	i.position = p
	i.rotation_degrees = rot
	add_child(i)
	return i

func _boite(t: Vector3) -> BoxMesh:
	var b := BoxMesh.new()
	b.size = t
	return b

func _tube(r: float, h: float, r2: float = -1.0) -> CylinderMesh:
	var c := CylinderMesh.new()
	c.bottom_radius = r
	c.top_radius = r if r2 < 0.0 else r2
	c.height = h
	c.radial_segments = 20
	return c

func _monter() -> void:
	var kaki := _mat(Color(0.2, 0.22, 0.14), 0.62, 0.15)
	var noir := _mat(Color(0.035, 0.035, 0.035), 0.5, 0.1)
	var acier := _mat(Color(0.45, 0.44, 0.42), 0.38, 0.9)
	_piece(_boite(Vector3(0.44, 0.25, 0.28)), kaki, Vector3(0, 0.135, 0))
	for x: float in [-0.215, 0.215]:
		for z: float in [-0.135, 0.135]:
			_piece(_boite(Vector3(0.022, 0.262, 0.022)), acier, Vector3(x, 0.135, z))
	_piece(_boite(Vector3(0.4, 0.21, 0.012)), noir, Vector3(0, 0.135, -0.144))
	_cadran = StandardMaterial3D.new()
	_cadran.albedo_color = Color(0.1, 0.09, 0.06)
	_cadran.roughness = 0.12
	_piece(_boite(Vector3(0.13, 0.055, 0.006)), _cadran, Vector3(-0.095, 0.19, -0.152))
	for l: Array in [["3   4   5   6   7   8", 0.198, 22], ["| . | . | . | . | . |", 0.184, 20]]:
		var g := Label3D.new()
		g.text = l[0]
		g.font_size = l[2]
		g.pixel_size = 0.0006
		g.modulate = Color(0.08, 0.05, 0.02)
		g.outline_size = 0
		g.position = Vector3(-0.095, l[1], -0.156)
		g.rotation_degrees.y = 180.0
		add_child(g)
	_piece(_boite(Vector3(0.002, 0.045, 0.002)), _mat(Color(0.7, 0.05, 0.03), 0.4, 0.0), Vector3(-0.075, 0.19, -0.157))
	for i in 5:
		_piece(_tube(0.016, 0.026), acier if i % 2 else noir, Vector3(0.02 + 0.042 * i, 0.19, -0.16), Vector3(90, 0, 0))
	for i in 3:
		_piece(_tube(0.026, 0.03), noir, Vector3(-0.14 + 0.085 * i, 0.09, -0.163), Vector3(90, 0, 0))
	for i in 7:
		_piece(_boite(Vector3(0.09, 0.005, 0.004)), acier, Vector3(0.13, 0.06 + 0.011 * i, -0.152))
	for z: float in [-0.06, 0.06]:
		_piece(_tube(0.006, 0.04), acier, Vector3(z, 0.28, 0))
	_piece(_tube(0.009, 0.14), noir, Vector3(0, 0.3, 0), Vector3(0, 0, 90))
	_piece(_tube(0.014, 0.05), noir, Vector3(0.19, 0.285, 0.1))
	_piece(_tube(0.005, 1.5, 0.0015), acier, Vector3(0.19, 1.05, 0.1))
	_piece(_boite(Vector3(0.045, 0.035, 0.19)), noir, Vector3(-0.17, 0.28, 0.01), Vector3(0, 12, 0))
	var f := CollisionShape3D.new()
	var b := BoxShape3D.new()
	b.size = Vector3(0.46, 0.3, 0.32)
	f.shape = b
	f.position.y = 0.15
	add_child(f)
	_lampe = OmniLight3D.new()
	_lampe.light_color = Color(1.0, 0.62, 0.25)
	_lampe.light_energy = 0.0
	_lampe.omni_range = 1.4
	_lampe.position = Vector3(-0.09, 0.2, -0.24)
	add_child(_lampe)
	_souffle = AudioStreamPlayer3D.new()
	_souffle.unit_size = 4.0
	_souffle.max_distance = 45.0
	_souffle.stream = souffle()
	add_child(_souffle)

## Souffle radio fabriqué par le code : bruit filtré, porteuse et craquements.
static var _bande_souffle: AudioStreamWAV

static func souffle() -> AudioStreamWAV:
	if _bande_souffle == null:
		_bande_souffle = _gresillement()
	return _bande_souffle

static func _gresillement() -> AudioStreamWAV:
	var h := RandomNumberGenerator.new()
	h.seed = 7
	var n := 22050 * 4
	var d := PackedByteArray()
	d.resize(n * 2)
	var bas := 0.0
	var craque := 0.0
	for i in n:
		bas = lerpf(bas, h.randf_range(-1, 1), 0.45)
		if h.randf() < 0.0004:
			craque = h.randf_range(0.4, 1.0)
		craque *= 0.985
		var t := float(i) / 22050.0
		var v := bas * (0.16 + 0.06 * sin(TAU * 0.5 * t)) + sin(TAU * 1240.0 * t) * 0.018 * (0.5 + 0.5 * sin(TAU * 0.75 * t)) + craque * h.randf_range(-0.5, 0.5)
		d.encode_s16(i * 2, int(clampf(v, -1, 1) * 30000.0))
	var s := AudioStreamWAV.new()
	s.format = AudioStreamWAV.FORMAT_16_BITS
	s.mix_rate = 22050
	s.loop_mode = AudioStreamWAV.LOOP_FORWARD
	s.loop_end = n
	s.data = d
	return s

func allumer() -> void:
	allumee = true
	_cadran.emission_enabled = true
	_cadran.emission = Color(1.0, 0.6, 0.22)
	_cadran.emission_energy_multiplier = 2.2
	_souffle.play()

func eteindre() -> void:
	allumee = false
	_cadran.emission_enabled = false
	_lampe.light_energy = 0.0
	_souffle.stop()

func _process(_d: float) -> void:
	if allumee:
		_lampe.light_energy = 0.55 + 0.08 * sin(Time.get_ticks_msec() * 0.031) + 0.05 * sin(Time.get_ticks_msec() * 0.0077)
