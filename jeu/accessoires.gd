class_name AccessoiresRecit
extends RefCounted
## Objets propres à l'histoire, fabriqués par le code : feuilles, récepteur, magnétophone, abri d'Élise, bateau.

const TAILLES: Dictionary = {"papier": Vector3(0.26, 0.05, 0.32), "recepteur": Vector3(0.16, 0.22, 0.12), "magnetophone": Vector3(0.34, 0.14, 0.26), "bh_batterie": Vector3(0.26, 0.23, 0.2), "bh_fusible": Vector3(0.1, 0.05, 0.05), "ammo_box": Vector3(0.1, 0.2, 0.28)}

static func objet(quoi: String, action: String) -> ObjetMission:
	var fait := quoi in ["papier", "recepteur", "magnetophone"]
	var o := ObjetMission.creer("" if fait else quoi, action, TAILLES[quoi])
	match quoi:
		"papier":
			_papier(o)
		"recepteur":
			_recepteur(o)
		"magnetophone":
			_magnetophone(o)
	return o

static func mat(c: Color, r: float, m: float = 0.0, emis: float = 0.0) -> StandardMaterial3D:
	var x := StandardMaterial3D.new()
	x.albedo_color = c
	x.roughness = r
	x.metallic = m
	if emis > 0.0:
		x.emission_enabled = true
		x.emission = c
		x.emission_energy_multiplier = emis
	return x

static func piece(n: Node3D, mesh: Mesh, m: Material, p: Vector3, rot: Vector3 = Vector3.ZERO) -> MeshInstance3D:
	var i := MeshInstance3D.new()
	i.mesh = mesh
	i.material_override = m
	i.position = p
	i.rotation_degrees = rot
	n.add_child(i)
	return i

static func boite(x: float, y: float, z: float) -> BoxMesh:
	var b := BoxMesh.new()
	b.size = Vector3(x, y, z)
	return b

static func tube(r: float, h: float, r2: float = -1.0) -> CylinderMesh:
	var c := CylinderMesh.new()
	c.bottom_radius = r
	c.top_radius = r if r2 < 0.0 else r2
	c.height = h
	c.radial_segments = 20
	c.rings = 1
	return c

## Feuille écrite, un peu gondolée, tenue par un caillou.
static func _papier(o: Node3D) -> void:
	var l := Image.create(128, 180, false, Image.FORMAT_RGB8)
	l.fill(Color(0.76, 0.71, 0.60))
	var h := RandomNumberGenerator.new()
	h.seed = 11
	for i in 15:
		var x := 14
		var y := 20 + i * 10
		while x < (70 if i % 5 == 4 else 112):
			var m := h.randi_range(5, 15)
			for a in m:
				l.set_pixel(mini(x + a, 127), y + h.randi_range(-1, 1), Color(0.20, 0.19, 0.24))
			x += m + 4
	l.generate_mipmaps()
	var s := StandardMaterial3D.new()
	s.albedo_texture = ImageTexture.create_from_image(l)
	s.roughness = 0.95
	s.cull_mode = BaseMaterial3D.CULL_DISABLED
	var st := SurfaceTool.new()
	st.begin(Mesh.PRIMITIVE_TRIANGLES)
	for j in 7:
		for i in 5:
			var u := i / 4.0
			var v := j / 6.0
			st.set_uv(Vector2(u, v))
			st.add_vertex(Vector3((u - 0.5) * 0.21, 0.006 + 0.012 * pow(absf(u - 0.5) * 2.0, 2.0) * (0.4 + v) + 0.004 * sin(v * 7.0), (v - 0.5) * 0.297))
	for j in 6:
		for i in 4:
			var a := j * 5 + i
			for x: int in [a, a + 1, a + 5, a + 1, a + 6, a + 5]:
				st.add_index(x)
	st.generate_normals()
	piece(o, st.commit(), s, Vector3.ZERO, Vector3(0, 24, 0))

static func _recepteur(o: Node3D) -> void:
	var kaki := mat(Color(0.17, 0.19, 0.12), 0.6, 0.1)
	var noir := mat(Color(0.03, 0.03, 0.03), 0.45)
	var acier := mat(Color(0.5, 0.49, 0.46), 0.35, 0.9)
	piece(o, boite(0.085, 0.17, 0.045), kaki, Vector3(0, 0.086, 0))
	piece(o, boite(0.089, 0.05, 0.049), noir, Vector3(0, 0.026, 0))
	for i in 6:
		piece(o, boite(0.055, 0.0035, 0.003), noir, Vector3(0, 0.072 + i * 0.008, 0.0235))
	piece(o, boite(0.05, 0.018, 0.003), mat(Color(0.75, 0.52, 0.22), 0.2, 0.0, 0.5), Vector3(0, 0.142, 0.0235))
	piece(o, tube(0.010, 0.018), noir, Vector3(-0.022, 0.18, 0))
	piece(o, tube(0.007, 0.014), acier, Vector3(0.002, 0.178, 0))
	piece(o, tube(0.0035, 0.34, 0.002), acier, Vector3(0.03, 0.34, 0))

static func _magnetophone(o: Node3D) -> void:
	var gris := mat(Color(0.23, 0.24, 0.22), 0.55, 0.3)
	var noir := mat(Color(0.03, 0.03, 0.03), 0.4)
	var acier := mat(Color(0.55, 0.54, 0.5), 0.3, 0.9)
	piece(o, boite(0.32, 0.08, 0.24), gris, Vector3(0, 0.04, 0))
	piece(o, boite(0.30, 0.006, 0.22), noir, Vector3(0, 0.082, 0))
	for x: float in [-0.075, 0.075]:
		var b := Node3D.new()
		b.name = "Bobine%d" % (0 if x < 0.0 else 1)
		b.position = Vector3(x, 0.092, -0.03)
		o.add_child(b)
		piece(b, tube(0.062, 0.006), mat(Color(0.17, 0.09, 0.05), 0.35), Vector3.ZERO)
		piece(b, tube(0.018, 0.012), acier, Vector3.ZERO)
		for k in 3:
			piece(b, boite(0.013, 0.004, 0.062), acier, Vector3(0, 0.006, 0) + Basis(Vector3.UP, k * TAU / 3.0) * Vector3(0, 0, 0.032), Vector3(0, k * 120.0, 0))
	for i in 5:
		piece(o, boite(0.028, 0.014, 0.02), mat(Color(0.55, 0.08, 0.05), 0.5) if i == 0 else acier, Vector3(-0.09 + i * 0.045, 0.09, 0.085))
	piece(o, tube(0.006, 0.26), noir, Vector3(0, 0.05, 0.15), Vector3(0, 0, 90))

## La bande est lancée : les bobines tournent.
static func tourner(o: Node3D) -> void:
	for i in 2:
		var b := o.get_node_or_null("Bobine%d" % i)
		if b:
			b.create_tween().set_loops().tween_property(b, "rotation:y", -TAU, 3.2 if i else 2.6).from(0.0)

static func _modele(n: Node3D, nom: String, p: Vector3, tour: float, echelle: float = 1.0) -> Node3D:
	var c := "res://import/%s/%s.gltf" % [nom, nom]
	if not ResourceLoader.exists(c):
		return null
	var m := (load(c) as PackedScene).instantiate() as Node3D
	m.scale = Vector3.ONE * echelle
	m.position = p
	m.rotation.y = tour
	n.add_child(m)
	return m

static func _dur(n: Node3D, t: Vector3, p: Vector3, matiere: String = "bois") -> void:
	var c := StaticBody3D.new()
	c.set_meta("matiere", matiere)
	var f := CollisionShape3D.new()
	var b := BoxShape3D.new()
	b.size = t
	f.shape = b
	c.add_child(f)
	c.position = p
	n.add_child(c)

## Abri d'Élise au sommet de la colline : bâche tendue, caisse, lanterne, sac, antenne avec sa lampe rouge.
static func abri(parent: Node3D, o: Vector3, sol: Callable) -> void:
	var n := Node3D.new()
	n.name = "Abri"
	parent.add_child(n)
	n.global_position = o
	var y := func(x: float, z: float) -> float: return float(sol.call(o.x + x, o.z + z)) - o.y
	var bois := mat(Color(0.20, 0.15, 0.10), 0.9)
	var noir := mat(Color(0.02, 0.02, 0.02), 0.6)
	var hc := 0.5
	var yc: float = y.call(0.0, -1.0)
	var caisse := _modele(n, "wooden_military_crate", Vector3(0, yc, -1.0), 0.1)
	if caisse:
		var b := AABB()
		for m: MeshInstance3D in caisse.find_children("*", "MeshInstance3D", true, false):
			var bb: AABB = (caisse.transform.affine_inverse() * _vers(m, n)) * m.get_aabb()
			b = bb if b.size == Vector3.ZERO else b.merge(bb)
		var k := 0.92 / maxf(b.size.x, b.size.z)
		caisse.scale = Vector3.ONE * k
		caisse.position.y = yc - b.position.y * k - 0.02
		if b.size.z > b.size.x:
			caisse.rotation.y += PI / 2.0
		caisse.position -= Basis(Vector3.UP, caisse.rotation.y) * Vector3(b.get_center().x, 0, b.get_center().z) * k
		hc = b.size.y * k - 0.02
	_dur(n, Vector3(0.9, hc, 0.5), Vector3(0, yc + hc * 0.5, -1.0))
	_modele(n, "bh_lanterne", Vector3(-0.33, yc + hc, -1.08), 0.6)
	var l := OmniLight3D.new()
	l.light_color = Color(1.0, 0.62, 0.30)
	l.light_energy = 1.5
	l.omni_range = 7.0
	l.shadow_enabled = true
	l.position = Vector3(-0.33, yc + hc + 0.34, -1.02)
	n.add_child(l)
	# bâche : deux piquets devant, bord arrière fixé au sol
	for x: float in [-1.55, 1.55]:
		piece(n, tube(0.028, 2.1, 0.022), bois, Vector3(x, (y.call(x, -0.35) as float) + 0.9, -0.35), Vector3(3.0 * signf(x), 0, 0))
	var st := SurfaceTool.new()
	st.begin(Mesh.PRIMITIVE_TRIANGLES)
	for j in 13:
		for i in 17:
			var u := i / 16.0
			var v := j / 12.0
			var x := lerpf(-1.6, 1.6, u)
			var z := lerpf(-0.3, -2.6, v)
			var h := lerpf((y.call(x, -0.35) as float) + 1.88, (y.call(x, z) as float) + 0.06, v) - 0.17 * sin(u * PI) * sin(minf(1.0, v * 1.15) * PI) - 0.09 * sin(u * PI) * (1.0 - v)
			h += 0.018 * sin(u * 23.0 + v * 9.0) * sin(v * PI) + 0.012 * sin(v * 31.0 + u * 6.0)
			st.set_uv(Vector2(u * 3.0, v * 2.4))
			st.add_vertex(Vector3(x, h, z))
	for j in 12:
		for i in 16:
			var a := j * 17 + i
			for q: int in [a, a + 17, a + 1, a + 1, a + 17, a + 18]:
				st.add_index(q)
	st.generate_normals()
	st.generate_tangents()
	var toile := mat(Color(0.19, 0.20, 0.13), 0.85)
	toile.cull_mode = BaseMaterial3D.CULL_DISABLED
	toile.backlight_enabled = true
	toile.backlight = Color(0.10, 0.10, 0.06)
	var bruit := FastNoiseLite.new()
	bruit.frequency = 0.25
	var tn := NoiseTexture2D.new()
	tn.noise = bruit
	tn.as_normal_map = true
	tn.seamless = true
	tn.bump_strength = 3.0
	toile.normal_enabled = true
	toile.normal_scale = 0.5
	toile.normal_texture = tn
	toile.uv1_scale = Vector3.ONE * 2.0
	piece(n, st.commit(), toile, Vector3.ZERO)
	# sac et manteau
	_modele(n, "trashbag", Vector3(0.95, y.call(0.95, -1.5), -1.5), 1.2, 0.55)
	_modele(n, "cardboard_box_01", Vector3(-1.05, y.call(-1.05, -1.45), -1.45), 0.5, 0.8)
	# antenne : mât, haubans, fil tendu vers l'abri, lampe rouge visible de loin
	var pa := Vector3(2.9, y.call(2.9, -2.4), -2.4)
	piece(n, tube(0.032, 6.4, 0.018), mat(Color(0.35, 0.35, 0.33), 0.5, 0.8), pa + Vector3(0, 3.1, 0))
	for k in 3:
		piece(n, boite(0.9 - k * 0.2, 0.012, 0.012), noir, pa + Vector3(0, 5.4 + k * 0.34, 0), Vector3(0, 20, 0))
	for k in 3:
		var a := k * TAU / 3.0 + 0.4
		var bas := pa + Vector3(cos(a) * 2.0, 0, sin(a) * 2.0)
		bas.y = y.call(bas.x, bas.z)
		_fil(n, pa + Vector3(0, 4.9, 0), bas, 0.006, 0.0, noir)
	_fil(n, pa + Vector3(0, 5.3, 0), Vector3(0.3, yc + hc + 0.04, -1.1), 0.007, 0.5, noir)
	var rouge := mat(Color(1.0, 0.06, 0.03), 0.4, 0.0, 14.0)
	var boule := SphereMesh.new()
	boule.radius = 0.05
	boule.height = 0.1
	piece(n, boule, rouge, pa + Vector3(0, 6.36, 0))
	var lr := OmniLight3D.new()
	lr.light_color = Color(1.0, 0.08, 0.04)
	lr.light_energy = 1.6
	lr.omni_range = 9.0
	lr.light_volumetric_fog_energy = 5.0
	lr.position = pa + Vector3(0, 6.3, 0)
	n.add_child(lr)
	var w := lr.create_tween().set_loops()
	w.tween_method(func(v: float) -> void:
		lr.light_energy = 1.6 * v
		rouge.emission_energy_multiplier = 1.0 + 13.0 * v, 1.0, 0.15, 1.1)
	w.tween_method(func(v: float) -> void:
		lr.light_energy = 1.6 * v
		rouge.emission_energy_multiplier = 1.0 + 13.0 * v, 0.15, 1.0, 0.5)
	_dur(n, Vector3(0.1, 2.5, 0.1), pa + Vector3(0, 1.25, 0), "metal")

static func _vers(m: Node3D, n: Node3D) -> Transform3D:
	var t := m.transform
	var p := m.get_parent()
	while p is Node3D and p != n:
		t = (p as Node3D).transform * t
		p = p.get_parent()
	return t

static func _fil(n: Node3D, a: Vector3, b: Vector3, r: float, mou: float, m: Material) -> void:
	var pas := 1 if mou == 0.0 else 9
	var p := a
	for i in pas:
		var u := (i + 1.0) / pas
		var q := a.lerp(b, u) - Vector3.UP * mou * sin(u * PI)
		var s := piece(n, tube(r, p.distance_to(q)), m, (p + q) * 0.5)
		var d := (q - p).normalized()
		var x := d.cross(Vector3.FORWARD if absf(d.z) < 0.9 else Vector3.RIGHT).normalized()
		s.basis = Basis(x, d, x.cross(d))
		p = q

## Le Vigilant, moteur au ralenti : coque, cabine, feux de bord. Vu de loin et de nuit.
static func bateau(parent: Node3D, p: Vector3) -> void:
	if parent.has_node("Vigilant"):
		return
	var n := Node3D.new()
	n.name = "Vigilant"
	parent.add_child(n)
	n.global_position = Vector3(p.x, 0.0, p.z)
	n.rotation.y = 0.5
	var st := SurfaceTool.new()
	st.begin(Mesh.PRIMITIVE_TRIANGLES)
	for i in 21:
		var u := i / 20.0
		var z := lerpf(-4.6, 4.6, u)
		var l := 1.55 * pow(1.0 - pow(absf(minf(0.0, (u - 0.55) / -0.55) if u > 0.55 else (0.55 - u) / 0.55), 2.4), 0.6) if u < 0.55 else lerpf(1.55, 1.25, (u - 0.55) / 0.45)
		var h := 1.15 + 0.75 * pow(1.0 - u, 2.2)
		for s: Vector2 in [Vector2(-1, 1), Vector2(-0.82, 0.35), Vector2(-0.45, -0.4), Vector2(0.45, -0.4), Vector2(0.82, 0.35), Vector2(1, 1)]:
			st.add_vertex(Vector3(s.x * maxf(l, 0.03), h * s.y if s.y > 0.0 else s.y, z))
	for i in 20:
		for j in 5:
			var a := i * 6 + j
			for q: int in [a, a + 1, a + 6, a + 1, a + 7, a + 6]:
				st.add_index(q)
	st.generate_normals()
	var coque := mat(Color(0.10, 0.16, 0.19), 0.55)
	coque.cull_mode = BaseMaterial3D.CULL_DISABLED
	piece(n, st.commit(), coque, Vector3.ZERO)
	var blanc := mat(Color(0.52, 0.51, 0.46), 0.6)
	var noir := mat(Color(0.03, 0.03, 0.03), 0.5)
	var vitre := mat(Color(1.0, 0.72, 0.38), 0.2, 0.0, 1.6)
	piece(n, boite(2.3, 0.08, 7.4), mat(Color(0.22, 0.17, 0.12), 0.9), Vector3(0, 0.85, 0.7))
	piece(n, boite(1.7, 1.5, 2.1), blanc, Vector3(0, 1.6, 1.1))
	piece(n, boite(2.0, 0.09, 2.6), blanc, Vector3(0, 2.42, 1.0))
	for x: float in [-0.52, 0.0, 0.52]:
		piece(n, boite(0.44, 0.55, 0.04), vitre, Vector3(x, 1.95, 0.04))
	for x: float in [-0.86, 0.86]:
		piece(n, boite(0.04, 0.5, 1.2), vitre, Vector3(x, 1.95, 1.0))
	piece(n, tube(0.05, 3.2, 0.03), noir, Vector3(0, 4.0, 1.4))
	_fil(n, Vector3(0, 5.5, 1.4), Vector3(0, 1.9, -4.5), 0.012, 0.0, noir)
	_fil(n, Vector3(0, 5.5, 1.4), Vector3(0, 1.2, 4.5), 0.012, 0.0, noir)
	for f: Array in [[Vector3(-1.3, 1.9, -2.6), Color(1, 0.05, 0.03), 1.2], [Vector3(1.3, 1.9, -2.6), Color(0.05, 1, 0.25), 1.2], [Vector3(0, 5.6, 1.4), Color(1, 0.86, 0.62), 4.0], [Vector3(0, 2.3, -0.6), Color(1, 0.75, 0.45), 2.5]]:
		var l := OmniLight3D.new()
		l.light_color = f[1]
		l.light_energy = f[2]
		l.omni_range = 9.0
		l.position = f[0]
		l.light_volumetric_fog_energy = 3.0
		n.add_child(l)
		var b := SphereMesh.new()
		b.radius = 0.06
		b.height = 0.12
		piece(n, b, mat(f[1], 0.4, 0.0, 9.0), f[0])
	var w := n.create_tween().set_loops()
	w.tween_property(n, "rotation:z", 0.022, 2.1).set_trans(Tween.TRANS_SINE)
	w.tween_property(n, "rotation:z", -0.022, 2.1).set_trans(Tween.TRANS_SINE)
