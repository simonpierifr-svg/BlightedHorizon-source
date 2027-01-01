extends Node3D
## Terrain factice : pente, bosses, murs, arbres, petit lac au nord.
signal pret
const EAU := 0.0
var fines := true
func hauteur(x: float, z: float) -> float:
	var h := 1.5 + maxf(0.0, x - 12.0) * 0.32 + sin(x * 0.35) * cos(z * 0.31) * 0.28 + maxf(0.0, -x - 25.0) * 0.12
	if z < -60.0: h -= (-60.0 - z) * 0.3
	return h
func depart() -> Transform3D: return Transform3D(Basis.IDENTITY, Vector3(0, hauteur(0, 0), 0))
func matiere(_p: Vector3) -> String: return "terre"
func lieux_infectes() -> Array[Vector3]:
	var l: Array[Vector3] = []
	for i in 24: var a := i * 2.4; var r := 30.0 + i * 2.0; var p := Vector3(cos(a) * r, 0, sin(a) * r); p.y = hauteur(p.x, p.z); l.append(p)
	return l
func _ready() -> void:
	var n := 201; var hm := HeightMapShape3D.new(); hm.map_width = n; hm.map_depth = n; var d := PackedFloat32Array(); d.resize(n * n)
	for z in n: for x in n: d[z * n + x] = hauteur(x - 100, z - 100)
	hm.map_data = d; _corps(hm, Vector3.ZERO)
	var st := SurfaceTool.new(); st.begin(Mesh.PRIMITIVE_TRIANGLES)
	for z in range(-100, 100): for x in range(-100, 100):
		if fines and maxi(absi(x), absi(z)) > 40: continue
		for q: Vector2i in [Vector2i(0, 0), Vector2i(1, 0), Vector2i(0, 1), Vector2i(1, 0), Vector2i(1, 1), Vector2i(0, 1)]: st.set_uv(Vector2(x + q.x, z + q.y) * 0.3); st.add_vertex(Vector3(x + q.x, hauteur(x + q.x, z + q.y), z + q.y))
	st.generate_normals(); st.generate_tangents(); var m := MeshInstance3D.new(); m.mesh = st.commit(); var ma := StandardMaterial3D.new(); ma.albedo_color = Color(0.30, 0.28, 0.23); ma.roughness = 0.7
	ma.albedo_texture = load("res://infectes/textures/bruit.png"); ma.albedo_texture = null; m.material_override = ma; add_child(m)
	mur(Vector3(0, 0, -16), Vector3(9, 3, 0.4)); mur(Vector3(-4.3, 0, -13.5), Vector3(0.4, 3, 5)); mur(Vector3(4.3, 0, -13.5), Vector3(0.4, 3, 5))
	for i in 40:
		var a := i * 2.399; var r := 20.0 + i * 1.3; var c := CylinderShape3D.new(); c.radius = 0.25; c.height = 5.0; var p := Vector3(cos(a) * r, 0, sin(a) * r); p.y = hauteur(p.x, p.z) + 2.0; _corps(c, p)
	pret.emit()
func mur(p: Vector3, t: Vector3) -> void:
	var b := BoxShape3D.new(); b.size = t; p.y = hauteur(p.x, p.z) + t.y * 0.5 - 0.4; var c := _corps(b, p)
	var m := MeshInstance3D.new(); var bm := BoxMesh.new(); bm.size = t; m.mesh = bm; var ma := StandardMaterial3D.new(); ma.albedo_color = Color(0.25, 0.24, 0.22); m.material_override = ma; c.add_child(m)
func _corps(s: Shape3D, p: Vector3) -> StaticBody3D:
	var b := StaticBody3D.new(); var c := CollisionShape3D.new(); c.shape = s; b.add_child(c); b.position = p; b.collision_layer = 1; add_child(b); return b
