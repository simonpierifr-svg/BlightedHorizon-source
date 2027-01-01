class_name MondeMaille extends RefCounted
## Petit accumulateur de triangles : quads et poutres avec UV en mètres.
var P := PackedVector3Array(); var N := PackedVector3Array(); var U := PackedVector2Array(); var C := PackedColorArray(); var I := PackedInt32Array()
var al := RandomNumberGenerator.new()

## sens horaire vu de face (convention Godot)
func quad(a: Vector3, b: Vector3, c: Vector3, d: Vector3, ua := Vector2.ZERO, ub := Vector2.ZERO, uc := Vector2.ZERO, ud := Vector2.ZERO, r := Color.BLACK, r2 := Color(-1, 0, 0)) -> void:
	var n := (c - a).cross(b - a); if n.length_squared() < 1e-12: n = (d - a).cross(c - a)
	n = n.normalized(); var i := P.size(); P.append_array([a, b, c, d]); N.append_array([n, n, n, n]); U.append_array([ua, ub, uc, ud])
	if r2.r < 0.0: r2 = r
	C.append_array([r, r2, r2, r]); I.append_array([i, i + 1, i + 2, i, i + 2, i + 3])

## pièces cassables : [premier sommet, nombre, transformation, taille, groupe]. couper = longueur maximale d'un tronçon (0 = ne rien noter)
var couper := 0.0; var pieces := []; var _groupe := 0

## poutre : l'axe le plus long suit le fil du bois
func boite(t: Transform3D, s: Vector3) -> void:
	var ax := s.max_axis_index(); var du := al.randf() * 1.6; var dv := al.randf() * 2.0
	if couper <= 0.0: _bloc(t, s, ax, du, dv); return
	_groupe += 1; var n := maxi(1, ceili(s[ax] / couper)); var l := s; l[ax] = s[ax] / n
	for i in n:
		var v := Vector3.ZERO; v[ax] = (i + 0.5) * l[ax] - s[ax] * 0.5; var v0 := P.size(); var tt := t * Transform3D(Basis(), v); _bloc(tt, l, ax, du, dv + v[ax]); pieces.append([v0, P.size() - v0, tt, l, _groupe])

func _bloc(t: Transform3D, s: Vector3, ax: int, du: float, dv: float) -> void:
	for f in 6:
		var n := Vector3.ZERO; n[f / 2] = 1.0 if f % 2 == 0 else -1.0; var q := Vector3.ZERO; var w := Vector3.ZERO
		var ia := (f / 2 + 1) % 3; var ib := (f / 2 + 2) % 3; q[ia] = 1.0; w[ib] = 1.0
		if q.cross(w).dot(n) > 0.0: var z := q; q = w; w = z; var y := ia; ia = ib; ib = y
		var h := s * 0.5; var o := n * h; var a := q * h[ia]; var b := w * h[ib]; var pts := [o - a - b, o + a - b, o + a + b, o - a + b]; var uvs := []
		for p: Vector3 in pts: uvs.append((Vector2(p[ib], p[ia]) if ia == ax else Vector2(p[ia], p[ib])) + Vector2(du, dv) if ax != f / 2 else Vector2(p[ia] + du, p[ib] * 0.2 + dv))
		quad(t * pts[0], t * pts[1], t * pts[2], t * pts[3], uvs[0], uvs[1], uvs[2], uvs[3])

func poutre(a: Vector3, b: Vector3, l: float, h: float) -> void:
	var d := b - a; var up := Vector3.UP if absf(d.normalized().y) < 0.95 else Vector3.RIGHT
	boite(Transform3D(Basis.looking_at(d, up), (a + b) * 0.5), Vector3(l, h, d.length()))

func maillage(mat: Material) -> ArrayMesh:
	var a := []; a.resize(Mesh.ARRAY_MAX); a[Mesh.ARRAY_VERTEX] = P; a[Mesh.ARRAY_NORMAL] = N; a[Mesh.ARRAY_TEX_UV] = U; a[Mesh.ARRAY_COLOR] = C; a[Mesh.ARRAY_INDEX] = I
	var s := SurfaceTool.new(); s.create_from_arrays(a); s.generate_tangents(); var m := s.commit(); m.surface_set_material(0, mat); return m

## sans tangentes (matériaux projetés selon les axes) : bien plus rapide à refaire en jeu
func brut(mat: Material) -> ArrayMesh:
	var m := ArrayMesh.new()
	if P.is_empty(): return m
	var a := []; a.resize(Mesh.ARRAY_MAX); a[Mesh.ARRAY_VERTEX] = P; a[Mesh.ARRAY_NORMAL] = N; a[Mesh.ARRAY_COLOR] = C; a[Mesh.ARRAY_INDEX] = I
	m.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, a); m.surface_set_material(0, mat); return m
