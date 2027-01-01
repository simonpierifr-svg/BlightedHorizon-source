class_name MondeRelief extends RefCounted
## Relief de l'île : hauteurs (513 x 513, pas de 1 m) et masques (1024 x 1024, pas de 0,5 m).
## Tout vient de la graine ; le résultat est gardé dans cuit/relief.res (effacer ce fichier pour recalculer).
const GRAINE := 7319
const N := 513
const DEMI := 256.0
const M := 1024
const CACHE := "res://monde/cuit/relief.res"
const LAC := Vector2(-72, 48)
const MAISON := Vector2(47, -66)
const CAMP := Vector2(46, 86)
const COLLINE := Vector2(-93, -90)
const CLAIRIERE := Vector2(-6, -8)
const ROUTE: Array[Vector2] = [Vector2(150, -300), Vector2(140, -200), Vector2(126, -120), Vector2(124, -40), Vector2(133, 30), Vector2(130, 100), Vector2(116, 180), Vector2(120, 300)]
const SENTIERS := [
	[Vector2(124, -34), Vector2(104, -40), Vector2(80, -46), Vector2(56, -50), Vector2(34, -38), Vector2(18, -14), Vector2(6, 12), Vector2(-3, 38), Vector2(8, 62), Vector2(27, 80), Vector2(48, 78), Vector2(74, 88), Vector2(100, 78), Vector2(130, 70)],
	[Vector2(18, -14), Vector2(-8, -38), Vector2(-30, -66), Vector2(-56, -92), Vector2(-78, -101), Vector2(-93, -90)]]

var h := PackedFloat32Array()
var masque: Image            # R distance au sentier (m, 8 au plus), G distance à la route (m), B couvert forestier, A prairie
var carte: Image
var normales := PackedVector3Array()
var chemins: Array[PackedVector2Array] = []

static func lisse(a: float, b: float, x: float) -> float:
	var t := clampf((x - a) / (b - a), 0.0, 1.0); return t * t * (3.0 - 2.0 * t)

func courbe(pts: Array) -> PackedVector2Array:
	var c := Curve2D.new(); c.bake_interval = 0.5
	for i in pts.size():
		var t: Vector2 = (pts[mini(i + 1, pts.size() - 1)] - pts[maxi(i - 1, 0)]) / 6.0
		c.add_point(pts[i], -t, t)
	return c.get_baked_points()

## distance à la rive : positive dehors, négative dans l'eau
func rive(p: Vector2) -> float:
	var d := p - LAC; var a := d.angle()
	return d.length() - (61.0 + 9.0 * sin(a * 2.0 + 0.6) + 5.0 * sin(a * 3.0 - 1.0) + 2.4 * sin(a * 7.0 + 2.0) + 1.3 * sin(a * 13.0))

func generer() -> void:
	chemins = [courbe(ROUTE), courbe(SENTIERS[0]), courbe(SENTIERS[1])]
	if ResourceLoader.exists(CACHE):
		var r: Resource = load(CACHE)
		carte = r.get_meta("carte"); masque = r.get_meta("masque"); h = carte.get_data().to_float32_array()
	else:
		calculer()
		var r := Resource.new(); r.set_meta("carte", carte); r.set_meta("masque", masque)
		ResourceSaver.save(r, CACHE, ResourceSaver.FLAG_COMPRESS)
	normales.resize(N * N)
	for z in N:
		for x in N:
			var i := z * N + x
			normales[i] = Vector3(h[i - 1 if x > 0 else i] - h[i + 1 if x < N - 1 else i], 2.0, h[i - N if z > 0 else i] - h[i + N if z < N - 1 else i]).normalized()

func calculer() -> void:
	var f := FastNoiseLite.new(); f.seed = GRAINE; f.noise_type = FastNoiseLite.TYPE_SIMPLEX_SMOOTH; f.frequency = 0.0085; f.fractal_octaves = 5; f.fractal_gain = 0.45
	var g := FastNoiseLite.new(); g.seed = GRAINE + 1; g.noise_type = FastNoiseLite.TYPE_SIMPLEX_SMOOTH; g.frequency = 0.011; g.fractal_type = FastNoiseLite.FRACTAL_RIDGED; g.fractal_octaves = 4
	h.resize(N * N)
	for z in N:
		for x in N:
			var p := Vector2(x - DEMI, z - DEMI)
			var v := 6.5 + f.get_noise_2d(p.x, p.y) * 9.0
			var bord := maxf(absf(p.x), absf(p.y))
			var vers := maxf(0.0, p.normalized().dot(Vector2(-0.87, 0.5)))       # le couchant reste bas pour laisser passer le soleil
			v += lisse(150.0, 256.0, bord) * (30.0 + 14.0 * g.get_noise_2d(p.x, p.y)) * (1.0 - 0.78 * vers * vers) * (0.25 + 0.75 * lisse(14.0, 60.0, absf(p.x - 128.0)))
			var c := p.distance_to(Vector2(-88, -112))
			v += 21.0 * exp(-c * c / 2600.0) * (0.85 + 0.3 * g.get_noise_2d(p.x * 1.4, p.y * 1.4))
			# falaise : marche nette du versant qui regarde le lac
			var fa := (p - Vector2(-96, -78)).rotated(-0.25)
			var fx := 1.0 - lisse(26.0, 44.0, absf(fa.x))
			v += fx * 9.0 * (1.0 - lisse(-2.6, 2.6, fa.y + 3.0 * f.get_noise_2d(p.x * 3.0, 40.0))) * (1.0 - lisse(14.0, 40.0, -fa.y))
			h[z * N + x] = v
	erosion()
	var rive_d := PackedFloat32Array(); rive_d.resize(N * N)
	for z in N:
		for x in N:
			var i := z * N + x; var p := Vector2(x - DEMI, z - DEMI); var d := rive(p); rive_d[i] = d
			var creux := -4.6 * (1.0 - exp(d * 0.085)) if d < 0.0 else d * 0.085 + 0.02
			h[i] = lerpf(creux, h[i], lisse(1.0, 34.0, d))
			if d > 0.0: h[i] = maxf(h[i], minf(0.7, d * 0.085))
	plateau(MAISON, 9.0, 24.0, -1.0); plateau(CAMP, 15.0, 32.0, -1.0); plateau(COLLINE, 4.0, 11.0, hauteur(COLLINE.x, COLLINE.y))
	masque = Image.create_empty(M, M, false, Image.FORMAT_RGBAF)
	var rs := PackedFloat32Array(); rs.resize(M * M); rs.fill(8.0); var rr := rs.duplicate()
	graver(chemins[0], 30, 3.8, 15.0, rr, 0.12); graver(chemins[1], 12, 1.5, 6.0, rs, -0.12); graver(chemins[2], 10, 1.2, 5.0, rs, -0.1); plateau(COLLINE, 3.0, 7.0, -1.0)
	var tacheur := FastNoiseLite.new(); tacheur.seed = GRAINE + 5; tacheur.frequency = 0.022; tacheur.fractal_octaves = 3
	var d4 := PackedFloat32Array(); d4.resize(M * M * 4)
	for z in M:
		for x in M:
			var i := z * M + x; var p := Vector2(x * 0.5 - DEMI, z * 0.5 - DEMI)
			var libre := 1.0
			libre = minf(libre, lisse(13.0, 25.0, p.distance_to(MAISON))); libre = minf(libre, lisse(19.0, 31.0, p.distance_to(CAMP)))
			libre = minf(libre, lisse(11.0, 22.0, p.distance_to(COLLINE))); libre = minf(libre, lisse(9.0, 22.0, p.distance_to(CLAIRIERE)))
			libre = minf(libre, lisse(4.6, 7.9, absf(rr[i]))) if absf(rr[i]) < 8.0 else libre
			libre = minf(libre, 0.25 + 0.75 * lisse(1.4, 4.0, absf(rs[i])))
			libre = minf(libre, lisse(1.0, 9.0, rive(p)))
			var n := tacheur.get_noise_2d(p.x, p.y)
			var couvert := libre * lisse(-0.62, -0.25, n)
			d4[i * 4] = absf(rs[i]); d4[i * 4 + 1] = absf(rr[i])          # distances sans signe : sinon l'interpolation repasse par zéro à 8 m et dessine un faux chemin
			d4[i * 4 + 2] = couvert
			d4[i * 4 + 3] = clampf((1.0 - couvert) + lisse(0.1, 0.45, n) * 0.35, 0.0, 1.0)
	masque = Image.create_from_data(M, M, false, Image.FORMAT_RGBAF, d4.to_byte_array()); masque.convert(Image.FORMAT_RGBAH)
	carte = Image.create_from_data(N, N, false, Image.FORMAT_RF, h.to_byte_array())

func erosion() -> void:
	var al := RandomNumberGenerator.new(); al.seed = GRAINE + 2
	for goutte in 26000:
		var px := al.randf_range(2, N - 4); var pz := al.randf_range(2, N - 4); var dx := 0.0; var dz := 0.0; var v := 1.0; var eau := 1.0; var sed := 0.0
		for pas in 34:
			var ix := int(px); var iz := int(pz); var u := px - ix; var w := pz - iz; var i := iz * N + ix
			var a := h[i]; var b := h[i + 1]; var c := h[i + N]; var d := h[i + N + 1]
			var gx := (b - a) * (1.0 - w) + (d - c) * w; var gz := (c - a) * (1.0 - u) + (d - b) * u
			var ha := a * (1.0 - u) * (1.0 - w) + b * u * (1.0 - w) + c * (1.0 - u) * w + d * u * w
			dx = dx * 0.1 - gx * 0.9; dz = dz * 0.1 - gz * 0.9
			var l := sqrt(dx * dx + dz * dz)
			if l < 0.0001: break
			px += dx / l; pz += dz / l
			if px < 2.0 or pz < 2.0 or px > N - 4.0 or pz > N - 4.0: break
			ix = int(px); iz = int(pz); u = px - ix; w = pz - iz; var j := iz * N + ix
			var dh := h[j] * (1.0 - u) * (1.0 - w) + h[j + 1] * u * (1.0 - w) + h[j + N] * (1.0 - u) * w + h[j + N + 1] * u * w - ha
			var cap := maxf(-dh, 0.01) * v * eau * 3.5
			var dep := 0.0
			if sed > cap or dh > 0.0: dep = minf(dh, sed) if dh > 0.0 else (sed - cap) * 0.3
			else: dep = -minf((cap - sed) * 0.22, -dh)
			sed -= dep; dep *= 0.25; h[i] += dep; h[i + 1] += dep; h[i + N] += dep; h[i + N + 1] += dep
			v = sqrt(maxf(0.0, v * v - dh * 3.0)); eau *= 0.97

func plateau(c: Vector2, r0: float, r1: float, y: float) -> void:
	if y < 0.0: y = hauteur(c.x, c.y)
	for z in range(int(c.y - r1 + DEMI), int(c.y + r1 + DEMI) + 1):
		for x in range(int(c.x - r1 + DEMI), int(c.x + r1 + DEMI) + 1):
			h[z * N + x] = lerpf(y, h[z * N + x], lisse(r0, r1, Vector2(x - DEMI, z - DEMI).distance_to(c)))

## aplanit le sol sous un chemin et note l'écart signé à son axe
func graver(pts: PackedVector2Array, moyenne: int, demi: float, fondu: float, ecarts: PackedFloat32Array, dy: float) -> void:
	var hs := PackedFloat32Array(); var n := pts.size(); var brut := PackedFloat32Array()
	for p in pts: brut.append(hauteur(p.x, p.y))
	for i in n:
		var s := 0.0; var k := 0
		for j in range(maxi(0, i - moyenne * 2), mini(n, i + moyenne * 2 + 1), 2): s += brut[j]; k += 1
		hs.append(maxf(s / k, 0.85) + dy)
	var dist := {}; var haut := {}
	for i in range(0, n, 2):
		var p := pts[i]; var R := int(fondu) + 1; var cx := roundi(p.x + DEMI); var cz := roundi(p.y + DEMI)
		for z in range(maxi(0, cz - R), mini(N, cz + R + 1)):
			for x in range(maxi(0, cx - R), mini(N, cx + R + 1)):
				var d := Vector2(x - DEMI, z - DEMI).distance_to(p); var k := z * N + x
				if d < fondu and d < dist.get(k, 1e9): dist[k] = d; haut[k] = hs[i]
	for k: int in dist: h[k] = lerpf(haut[k], h[k], lisse(demi, fondu, dist[k]))
	for i in n - 1:
		var p := pts[i]; var t := (pts[i + 1] - p).normalized(); var cx := roundi((p.x + DEMI) * 2.0); var cz := roundi((p.y + DEMI) * 2.0)
		for z in range(maxi(0, cz - 16), mini(M, cz + 17)):
			for x in range(maxi(0, cx - 16), mini(M, cx + 17)):
				var q := Vector2(x * 0.5 - DEMI, z * 0.5 - DEMI) - p
				if absf(q.dot(t)) > 0.75: continue
				var l := t.cross(q); var k := z * M + x
				if absf(l) < absf(ecarts[k]): ecarts[k] = l

func hauteur(x: float, z: float) -> float:
	x = clampf(x + DEMI, 0.0, N - 1.001); z = clampf(z + DEMI, 0.0, N - 1.001)
	var ix := int(x); var iz := int(z); var u := x - ix; var w := z - iz; var i := iz * N + ix
	var b := h[i + 1]; var c := h[i + N]          # même diagonale (b-c) que le maillage et que la collision
	if u + w < 1.0: var a := h[i]; return a + (b - a) * u + (c - a) * w
	var d := h[i + N + 1]; return d + (c - d) * (1.0 - u) + (b - d) * (1.0 - w)

func normale(x: float, z: float) -> Vector3:
	return normales[clampi(roundi(z + DEMI), 0, N - 1) * N + clampi(roundi(x + DEMI), 0, N - 1)]

func lire(x: float, z: float) -> Color:
	return masque.get_pixel(clampi(roundi((x + DEMI) * 2.0), 0, M - 1), clampi(roundi((z + DEMI) * 2.0), 0, M - 1))

## tuiles de 32 m, un seul tampon de sommets et 4 niveaux d'indices choisis par le moteur, jupes contre les fentes
func tuiles(parent: Node3D, mat: Material) -> void:
	var lod := []
	for p in [1, 2, 4, 8]: lod.append(indices(p))
	for tz in 16:
		for tx in 16:
			var P := PackedVector3Array(); var R := PackedVector3Array(); var x0 := tx * 32; var z0 := tz * 32
			P.resize(35 * 35); R.resize(35 * 35)
			for j in 35:
				for i in 35:
					var ci := clampi(i - 1, 0, 32); var cj := clampi(j - 1, 0, 32); var k := (z0 + cj) * N + x0 + ci
					var jupe := 1.2 if ci != i - 1 or cj != j - 1 else 0.0
					P[j * 35 + i] = Vector3(ci - 16.0, h[k] - jupe, cj - 16.0); R[j * 35 + i] = normales[k]
			var a := []; a.resize(Mesh.ARRAY_MAX); a[Mesh.ARRAY_VERTEX] = P; a[Mesh.ARRAY_NORMAL] = R; a[Mesh.ARRAY_INDEX] = lod[0]
			var m := ArrayMesh.new(); m.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, a, [], {0.12: lod[1], 0.4: lod[2], 1.2: lod[3]}); m.surface_set_material(0, mat)
			var o := MeshInstance3D.new(); o.mesh = m; o.position = Vector3(x0 + 16.0 - DEMI, 0, z0 + 16.0 - DEMI); o.gi_mode = GeometryInstance3D.GI_MODE_STATIC
			parent.add_child(o)

func indices(p: int) -> PackedInt32Array:
	var l: Array[int] = [0]
	for i in range(0, 33, p): l.append(i + 1)
	l.append(34)
	var r := PackedInt32Array()
	for j in l.size() - 1:
		for i in l.size() - 1:
			var a := l[j] * 35 + l[i]; var b := l[j] * 35 + l[i + 1]; var c := l[j + 1] * 35 + l[i]; var d := l[j + 1] * 35 + l[i + 1]
			r.append_array([a, b, c, b, d, c])
	return r

func collision(corps: StaticBody3D) -> void:
	var s := HeightMapShape3D.new(); s.map_width = N; s.map_depth = N; s.map_data = h
	var c := CollisionShape3D.new(); c.shape = s; corps.add_child(c)
