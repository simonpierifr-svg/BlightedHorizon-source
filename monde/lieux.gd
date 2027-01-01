class_name MondeLieux extends Node3D
## Maison en ruine, camp militaire, route, ponton. Les modèles sont calés sur le sol d'après leur vraie boîte.
var relief: MondeRelief
var evites: Array[Vector3] = []
var reperes := {}
var al := RandomNumberGenerator.new()
var feu: OmniLight3D
var nuit := 0.0                     # 0 jour, 1 nuit : le feu baisse un peu, l'œil étant plus ouvert
var repere_maison := Transform3D(); var repere_tente := Transform3D()
var lampes: Array[OmniLight3D] = []; var balise: OmniLight3D; var _mat_lampe: ShaderMaterial; var _mat_balise: StandardMaterial3D; var _allume := -1.0; var sondes: Array[ReflectionProbe] = []; var fenetres: Array[SpotLight3D] = []
var _bati := {}
var _scenes := {}

func construire() -> void:
	al.seed = MondeRelief.GRAINE + 31
	for l in [Vector3(47, -66, 10.5), Vector3(46, 86, 17)]: evites.append(l)
	var t := Time.get_ticks_msec()
	for f: Callable in [maison, camp, route, ponton, falaises, eclairage]:
		f.call()
		if OS.get_cmdline_user_args().has("--chrono"): print("  ", f.get_method(), " ", Time.get_ticks_msec() - t)

func bati(couche: float, autres := {}) -> ShaderMaterial:
	var cle := str(couche, autres)
	if _bati.has(cle): return _bati[cle]
	var m := ShaderMaterial.new(); m.shader = load("res://monde/shaders/bati.gdshader"); m.set_shader_parameter("tex_a", load("res://matieres_mm/bati_a.png")); m.set_shader_parameter("tex_n", load("res://matieres_mm/bati_n.png")); m.set_shader_parameter("couche", couche)
	for k: String in autres: m.set_shader_parameter(k, autres[k])
	_bati[cle] = m; return m

func boite_de(o: Node3D) -> AABB:
	var b := AABB(); var pr := true
	for m: MeshInstance3D in o.find_children("*", "MeshInstance3D", true, false):
		var t := Transform3D(); var n: Node = m
		while n != o and n is Node3D: t = (n as Node3D).transform * t; n = n.get_parent()
		var bb := t * m.get_aabb(); b = bb if pr else b.merge(bb); pr = false
	return b

func sur(p: Vector2, y := 0.0) -> Vector3: return Vector3(p.x, relief.hauteur(p.x, p.y) + y, p.y)

## pose un modèle : taille (m) du plus grand côté ou 0, debout (axe Z vers le haut), incline (suit la pente), sol (Y imposé, sinon terrain)
func pose(nom: String, p: Vector2, rot: float, o := {}) -> Node3D:
	if not _scenes.has(nom): _scenes[nom] = load("res://import/%s/%s.gltf" % [nom, nom])
	var m: Node3D = _scenes[nom].instantiate(); var corps := StaticBody3D.new(); corps.name = nom; corps.set_meta("matiere", o.get("matiere", "metal")); corps.add_child(m)
	if o.get("debout", false): m.rotation.x = -PI / 2.0
	var enveloppe := Node3D.new(); corps.remove_child(m); enveloppe.add_child(m); var b := boite_de(enveloppe); enveloppe.remove_child(m); enveloppe.free(); corps.add_child(m)
	var k := 1.0
	if o.has("taille"): k = o.taille / b.size[b.size.max_axis_index()]
	m.transform = Transform3D(Basis().scaled(Vector3.ONE * k), -Vector3(b.get_center().x, b.position.y, b.get_center().z) * k) * m.transform
	var demi := b.size * k * 0.5; var y: float
	var ba := Basis(Vector3.UP, rot)
	if o.has("sol"): y = o.sol
	elif o.get("incline", false):
		var ax := ba.x * demi.x * 0.8; var az := ba.z * demi.z * 0.8; var h := func(v: Vector3) -> float: return relief.hauteur(p.x + v.x, p.y + v.z)
		var vx := ax * 2.0; vx.y = h.call(ax) - h.call(-ax); var vz := az * 2.0; vz.y = h.call(az) - h.call(-az); var up := vz.cross(vx).normalized(); ba = Basis(Quaternion(Vector3.UP, up)) * ba; y = (h.call(ax) + h.call(-ax) + h.call(az) + h.call(-az)) * 0.25 - 0.03
	else:
		y = 1e9
		for q: Vector3 in [Vector3.ZERO, ba.x * demi.x * 0.8, -ba.x * demi.x * 0.8, ba.z * demi.z * 0.8, -ba.z * demi.z * 0.8]: y = minf(y, relief.hauteur(p.x + q.x, p.y + q.z))
		y -= 0.015
	if o.has("penche"): ba = ba * Basis.from_euler(o.penche)
	corps.transform = Transform3D(ba, Vector3(p.x, y + o.get("dy", 0.0), p.y)); corps.set_meta("haut", demi.y * 2.0)
	for mi: MeshInstance3D in m.find_children("*", "MeshInstance3D", true, false):
		if o.has("mat"): for s in mi.mesh.get_surface_count(): mi.set_surface_override_material(s, o.mat)
		else: mouiller(mi)
		mi.visibility_range_end = o.get("portee", maxf(40.0, demi.length() * 70.0)); mi.gi_mode = GeometryInstance3D.GI_MODE_STATIC if demi.length() > 1.5 else GeometryInstance3D.GI_MODE_DISABLED
	var c := CollisionShape3D.new()
	if o.get("maille", false):
		var mi: MeshInstance3D = m.find_children("*", "MeshInstance3D", true, false)[0]; var f: PackedVector3Array = mi.mesh.get_faces(); var t := m.transform; var n: Node = mi
		var tl := Transform3D()
		while n != m: tl = (n as Node3D).transform * tl; n = n.get_parent()
		t = t * tl
		for i in f.size(): f[i] = t * f[i]
		var s := ConcavePolygonShape3D.new(); s.set_faces(f); c.shape = s
	else:
		var s := BoxShape3D.new(); s.size = demi * 2.0; c.shape = s; c.position.y = demi.y
	if o.get("collision", true): corps.add_child(c)
	else: c.free()
	add_child(corps); return corps

var _mouilles := {}
## après la pluie : matériaux un peu plus sombres et plus lisses
func mouiller(mi: MeshInstance3D) -> void:
	for s in mi.mesh.get_surface_count():
		var a: Material = mi.mesh.surface_get_material(s)
		if not a is BaseMaterial3D: continue
		if not _mouilles.has(a):
			var m: BaseMaterial3D = a.duplicate(); m.albedo_color = Color(m.albedo_color.r * 0.8, m.albedo_color.g * 0.8, m.albedo_color.b * 0.8, m.albedo_color.a); m.roughness *= 0.8; m.texture_filter = BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS_ANISOTROPIC; _mouilles[a] = m
			if a.resource_name == "glass": m.albedo_color = Color(0.085, 0.095, 0.085); m.roughness = 0.3          # fenêtres de la tente : le modèle arrive sans couleur, donc blanc
			if a.albedo_texture and a.albedo_texture.resource_path.contains("trashbag"): m.roughness_texture = null; m.metallic_texture = null; m.metallic = 0.0; m.roughness = 0.46          # la rugosité fournie vaut 0 : un miroir
			m.set_meta("c", m.albedo_color); m.set_meta("r", m.roughness)
		mi.set_surface_override_material(s, _mouilles[a])

func corps_de(parent: Node3D, m: ArrayMesh, matiere: String, collision := true, portee := 0.0) -> MeshInstance3D:
	var o := MeshInstance3D.new(); o.mesh = m; o.gi_mode = GeometryInstance3D.GI_MODE_STATIC; o.visibility_range_end = portee
	if collision:
		var c := StaticBody3D.new(); c.set_meta("matiere", matiere); var s := CollisionShape3D.new(); s.shape = m.create_trimesh_shape(); c.add_child(s); c.add_child(o); parent.add_child(c)
	else: parent.add_child(o)
	return o

func bloc_collision(parent: Node3D, t: Transform3D, s: Vector3, matiere: String) -> void:
	var c := StaticBody3D.new(); c.set_meta("matiere", matiere); var k := CollisionShape3D.new(); var b := BoxShape3D.new(); b.size = s; k.shape = b; c.add_child(k); c.transform = t; parent.add_child(c)

# ------------------------------------------------------------------ maison
const COUCHE_DEDANS := 1 << 9          # seuls refend, bois et meubles portent ombre devant les lampes des fenêtres
const EP := 0.42
## mur de a vers b (extérieur à droite de la marche... côté +n), trous = [u0, u1, v0, v1]
func mur(m: MondeMaille, a: Vector2, b: Vector2, n: Vector2, sommet: Callable, trous: Array) -> void:
	var L := a.distance_to(b); var d := (b - a) / L; var us := [0.0, L]
	for t in trous: us.append(t[0]); us.append(t[1])
	var u := 0.34
	while u < L: us.append(u); u += 0.34
	us.sort(); var pt := func(u_: float, y: float, k: float) -> Vector3: var q := a + d * u_ - n * k * EP; return Vector3(q.x, y, q.y)
	var face := func(u0: float, u1: float, y0: float, y1a: float, y1b: float, ta: float, tb: float) -> void:
		var ys := 0.0
		for k in [0.0, 1.0]:
			# découpé en hauteur pour que la couleur de ruine reste près du bord cassé
			var niv := [0.0, 0.8, 1.0]
			for i in 2:
				var a0 := lerpf(y0, y1a, niv[i]); var b0 := lerpf(y0, y1b, niv[i]); var a1 := lerpf(y0, y1a, niv[i + 1]); var b1 := lerpf(y0, y1b, niv[i + 1])
				var r0 := Color(clampf(1.0 - (minf(ta - a0, tb - b0)) / 0.9, 0.0, 1.0), 0, 0); var r1 := Color(clampf(1.0 - (minf(ta - a1, tb - b1)) / 0.9, 0.0, 1.0), 0, 0)
				var q := [pt.call(u0, a0, k), pt.call(u0, a1, k), pt.call(u1, b1, k), pt.call(u1, b0, k)]
				var dehors := Vector3(n.x, 0, n.y) * (1.0 if k == 0.0 else -1.0)
				if (q[2] - q[0]).cross(q[1] - q[0]).dot(dehors) < 0.0: q = [q[3], q[2], q[1], q[0]]
				m.quad(q[0], q[1], q[2], q[3], Vector2(), Vector2(), Vector2(), Vector2(), r0, r1)
	var plat := func(u0: float, u1: float, ya: float, yb: float, haut: bool, r: float) -> void:
		var q := [pt.call(u0, ya, 0.0), pt.call(u1, yb, 0.0), pt.call(u1, yb, 1.0), pt.call(u0, ya, 1.0)]
		if ((q[2] - q[0]).cross(q[1] - q[0]).y > 0.0) != haut: q = [q[3], q[2], q[1], q[0]]
		m.quad(q[0], q[1], q[2], q[3], Vector2(), Vector2(), Vector2(), Vector2(), Color(r, 0, 0))
	var joue := func(u_: float, y0: float, y1: float, sens: float, r: float) -> void:
		var q := [pt.call(u_, y0, 0.0), pt.call(u_, y1, 0.0), pt.call(u_, y1, 1.0), pt.call(u_, y0, 1.0)]
		if (q[2] - q[0]).cross(q[1] - q[0]).dot(Vector3(d.x, 0, d.y) * sens) < 0.0: q = [q[3], q[2], q[1], q[0]]
		m.quad(q[0], q[1], q[2], q[3], Vector2(), Vector2(), Vector2(), Vector2(), Color(r, 0, 0))
	for i in us.size() - 1:
		var u0: float = us[i]; var u1: float = us[i + 1]
		if u1 - u0 < 0.004: continue
		var ta: float = sommet.call(u0 + 0.001); var tb: float = sommet.call(u1 - 0.001); var um := (u0 + u1) * 0.5; var y := -0.6
		var tr := trous.filter(func(t: Array) -> bool: return t[0] < um and t[1] > um); tr.sort_custom(func(x: Array, z: Array) -> bool: return x[2] < z[2])
		for t: Array in tr:
			if t[2] >= minf(ta, tb) - 0.05: break
			if t[2] > y: face.call(u0, u1, y, t[2], t[2], ta, tb); plat.call(u0, u1, t[2], t[2], true, 0.0)
			y = t[3]
			if y < minf(ta, tb): plat.call(u0, u1, y, y, false, 0.0)
		if y < minf(ta, tb): face.call(u0, u1, y, ta, tb, ta, tb); plat.call(u0, u1, ta, tb, true, 1.0)
	for t: Array in trous:
		for s in 2:
			var h := minf(t[3], sommet.call(t[s])); if h > t[2]: joue.call(t[s], t[2], h, 1.0 if s == 0 else -1.0, 0.0)
	joue.call(0.0, -0.6, sommet.call(0.001), -1.0, 0.4); joue.call(L, -0.6, sommet.call(L - 0.001), 1.0, 0.4)

func maison() -> void:
	var h := Node3D.new(); h.name = "Maison"; var c := MondeRelief.MAISON; h.transform = Transform3D(Basis(Vector3.UP, -0.14), sur(c)); add_child(h); repere_maison = h.transform
	var X := 5.2; var Z := 4.1; var R0 := 0.24; var E1 := 3.14; var ht := 5.55; var pente := 0.80
	var bz := FastNoiseLite.new(); bz.seed = 77; bz.frequency = 0.9; bz.fractal_octaves = 3
	# le coin nord-est est tombé : le sommet du mur descend par marches de pierre
	var ruine := func(x: float, z: float, y: float) -> float:
		var d := Vector2(x - 5.4, (z + 4.6) * 0.85).length(); var chute := 2.0 + maxf(0.0, d - 1.2) * 1.15 + bz.get_noise_2d(x * 0.9 + z * 0.9, 3.0) * 0.9
		chute = snappedf(chute, 0.19) + bz.get_noise_2d(x * 9.0, z * 9.0) * 0.04
		return minf(y, chute)
	var cran := func(u: float) -> float: return (floorf(u / 0.34) + 0.5) * 0.34          # assises : hauteur constante par pierre
	var m := MondeMaille.new(); m.al.seed = 5
	var f0 := R0 + 0.95; var f1 := E1 + 0.85        # appuis
	var fen := func(u: float, v: float) -> Array: return [u - 0.58, u + 0.58, v, v + 1.16]
	var fen_s := [[-3.3, f0], [3.1, f0], [-3.3, f1], [-0.2, f1], [3.1, f1]]; var fen_n := [[2.6, f0], [-2.7, f1]]; var fen_o := [[0.2, f0], [0.2, f1]]; var fen_e := [[1.0, f0], [1.6, f1]]
	var tr := []; for w in fen_s: tr.append(fen.call(w[0] + X, w[1]))
	tr.append([X - 0.2 - 0.62, X - 0.2 + 0.62, R0 - 0.02, R0 + 2.24])
	mur(m, Vector2(-X, Z), Vector2(X, Z), Vector2(0, 1), func(u: float) -> float: return ruine.call(cran.call(u) - X, Z, ht), tr)
	tr = []; for w in fen_n: tr.append(fen.call(X - w[0], w[1]))
	mur(m, Vector2(X, -Z), Vector2(-X, -Z), Vector2(0, -1), func(u: float) -> float: return ruine.call(X - cran.call(u), -Z, ht), tr)
	var pignon := func(z: float) -> float: return ht + (Z - absf(z)) * pente
	tr = []; for w in fen_o: tr.append(fen.call(w[0] + Z - EP, w[1]))
	mur(m, Vector2(-X, -Z + EP), Vector2(-X, Z - EP), Vector2(-1, 0), func(u: float) -> float: return pignon.call(u - Z + EP) - 0.06, tr)
	tr = []; for w in fen_e: tr.append(fen.call(Z - EP - w[0], w[1]))
	mur(m, Vector2(X, Z - EP), Vector2(X, -Z + EP), Vector2(1, 0), func(u: float) -> float: return ruine.call(X, Z - EP - cran.call(u), pignon.call(Z - EP - u) - 0.06), tr)
	# refend intérieur du rez-de-chaussée
	var mr := MondeMaille.new(); mur(mr, Vector2(1.0, Z - EP), Vector2(1.0, -1.2), Vector2(1, 0), func(_u: float) -> float: return E1 - 0.2, [[1.6, 2.6, R0 - 0.02, R0 + 2.1]])
	var enduit := bati(1.0, {"couche2": 0.0, "echelle": 0.36, "echelle2": 0.42, "teinte": Color(1.18, 1.12, 1.0), "mousse": 0.45})
	corps_de(h, m.maillage(enduit), "pierre"); corps_de(h, mr.maillage(enduit), "pierre").layers |= COUCHE_DEDANS
	# encadrements du kit
	var pierre := bati(0.0, {"echelle": 0.3, "teinte": Color(1.25, 1.2, 1.1), "mousse": 0.6, "relief": 0.4}); var bois_p := bati(3.0, {"echelle": 0.9, "teinte": Color(0.62, 0.72, 0.66), "mousse": 0.25}); var verre := StandardMaterial3D.new(); verre.albedo_color = Color(0.24, 0.27, 0.25, 0.42); verre.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA; verre.roughness = 0.08; verre.metallic_specular = 0.8
	var kit := func(nom: String, p: Vector3, r: float) -> void:
		var o: Node3D = load("res://import/%s/%s.gltf" % [nom, nom]).instantiate(); h.add_child(o); o.transform = Transform3D(Basis(Vector3.UP, r), p)
		for mi: MeshInstance3D in o.find_children("*", "MeshInstance3D", true, false):
			for s in mi.mesh.get_surface_count():
				var nm := mi.mesh.surface_get_material(s).resource_name; mi.set_surface_override_material(s, {"pierre": pierre, "cadre": bois_p, "verre": verre, "metal": bati(5.0, {"echelle": 0.8})}.get(nm, pierre))
			mi.visibility_range_end = 120.0
	var jours := [[Vector3(-0.2, R0 + 0.7, Z), 0.0, 0.7]]          # ouvertures du rez-de-chaussée : position, orientation, force
	var i := 0
	for l in [[fen_s, 0.0], [fen_n, PI], [fen_o, -PI / 2], [fen_e, PI / 2]]:
		for w in l[0]:
			var p: Vector3 = Vector3(w[0], w[1], Z) if l[1] == 0.0 else (Vector3(w[0], w[1], -Z) if l[1] == PI else (Vector3(-X, w[1], w[0]) if l[1] < 0.0 else Vector3(X, w[1], w[0])))
			if w[1] == f0: jours.append([p, l[1], 0.42])
			if ruine.call(p.x, p.z, 99.0) < w[1] + 1.5: continue
			kit.call("kit_fenetre_rdc_brisee" if i % 3 != 2 else "kit_fenetre_rdc_vide", p, l[1]); i += 1
	kit.call("kit_porte", Vector3(-0.2, R0, Z), 0.0)
	for y in range(3): kit.call("kit_descente", Vector3(-X + 0.25, 2.55 + y, Z), 0.0)
	kit.call("kit_descente_bas", Vector3(-X + 0.25, 2.12, Z), 0.0)
	# bois : planchers, solives, escalier, charpente
	var b := MondeMaille.new(); b.al.seed = 8; var s := b.al
	var sx0 := -0.95; var sz1 := -2.45                     # trémie : x > sx0 et z < sz1
	var z := -Z + EP + 0.1
	while z < Z - EP - 0.05:
		var fin := 1.9 + bz.get_noise_2d(z * 5.0, 9.0) * 1.3 + s.randf_range(-0.12, 0.12); if z > 1.4: fin += 1.6
		if z < sz1 + 0.05: fin = sx0
		var x := -X + EP
		while x < fin - 0.05:
			var x2 := minf(fin, x + s.randf_range(2.2, 3.4)); if fin - x2 < 0.5: x2 = fin
			if not (x > -3.9 and s.randf() < 0.05): b.boite(Transform3D(Basis(Vector3.UP, s.randf_range(-0.004, 0.004)), Vector3((x + x2) * 0.5, E1 - 0.016 + s.randf_range(-0.003, 0.003), z)), Vector3(x2 - x - 0.006, 0.032, 0.172))
			x = x2
		z += 0.178
	var xs := -X + EP + 0.3
	while xs < 3.6: b.poutre(Vector3(xs, E1 - 0.13, sz1 if xs > sx0 else -Z + 0.2), Vector3(xs, E1 - 0.13, Z - 0.2 if xs < 2.2 else 1.2), 0.09, 0.19); xs += 0.62
	b.poutre(Vector3(sx0 - 0.05, E1 - 0.14, sz1 + 0.05), Vector3(3.1, E1 - 0.14, sz1 + 0.05), 0.11, 0.2)
	# escalier contre le mur nord : 16 marches, 1,05 m de large
	var n := 16; var zc := -Z + EP + 0.56; var x0 := sx0 + 4.3; var dx := 4.3 / n; var dy := (E1 - R0) / n
	for k in n: b.boite(Transform3D(Basis(), Vector3(x0 - (k + 0.5) * dx, R0 + (k + 1) * dy - 0.02, zc)), Vector3(dx + 0.03, 0.04, 1.02)); b.boite(Transform3D(Basis(), Vector3(x0 - k * dx - 0.012, R0 + (k + 0.5) * dy - 0.02, zc)), Vector3(0.022, dy, 1.0))
	for zz in [zc - 0.52, zc + 0.52]: b.poutre(Vector3(x0 + 0.05, R0 - 0.02, zz), Vector3(sx0, E1 - 0.12, zz), 0.05, 0.27)
	for k in [0, 5, 10]: b.poutre(Vector3(x0 - k * dx, R0 + k * dy, zc + 0.52), Vector3(x0 - k * dx, R0 + k * dy + 1.0, zc + 0.52), 0.06, 0.06)
	b.poutre(Vector3(x0, R0 + 0.98, zc + 0.52), Vector3(x0 - 10 * dx, R0 + 10 * dy + 0.98, zc + 0.52), 0.06, 0.07)
	var pentea := atan2(E1 - R0, 4.3); var lg := Vector2(4.3 + dx, E1 - R0 + dy).length()
	bloc_collision(h, Transform3D(Basis(Vector3.BACK, -pentea), Vector3(sx0 + 2.15 + dx * 0.5, (E1 + R0) * 0.5, zc) + Basis(Vector3.BACK, -pentea) * Vector3(0, -0.06, 0)), Vector3(lg, 0.12, 1.04), "bois")
	bloc_collision(h, Transform3D(Basis(), Vector3((-X + EP + sx0) * 0.5, E1 - 0.08, 0)), Vector3(sx0 + X - EP, 0.16, 2 * (Z - EP)), "bois")
	bloc_collision(h, Transform3D(Basis(), Vector3((sx0 + 1.5) * 0.5, E1 - 0.08, (sz1 + Z - EP) * 0.5)), Vector3(1.5 - sx0, 0.16, Z - EP - sz1), "bois")
	# charpente : ferme tous les 0,7 m, pannes, faîtage
	var fy := func(zz: float) -> float: return ht + (Z - absf(zz)) * pente
	b.poutre(Vector3(-X - 0.25, fy.call(0.0) - 0.16, 0), Vector3(2.1, fy.call(0.0) - 0.30, 0.03), 0.13, 0.2)
	var xr := -X + 0.05; var kr := 0
	while xr < 3.4:
		var cass := xr > 1.2
		if ruine.call(xr, Z, 99.0) > ht: b.poutre(Vector3(xr, fy.call(Z + 0.45) - 0.08 + 0.0, Z + 0.45), Vector3(xr, fy.call(0.0 if not cass else 1.9 + s.randf() * 1.2) - 0.08, 0.0 if not cass else 1.9 + s.randf() * 0.2), 0.075, 0.15)
		if kr % 3 != 2 and xr < 1.0: b.poutre(Vector3(xr, fy.call(Z + 0.4) - 0.08, -Z - 0.4), Vector3(xr, fy.call(0.0) - 0.1, 0.0), 0.075, 0.15)
		xr += 0.62; kr += 1
	for q in 9: # liteaux nus du versant nord
		var zz := -Z - 0.3 + q * 0.45; b.poutre(Vector3(-X - 0.2, fy.call(zz) + 0.0, zz), Vector3(-1.2 + s.randf_range(-1.6, 1.4), fy.call(zz) + 0.0, zz), 0.04, 0.03)
	# poutres et planches tombées
	for q in 9: var a := Vector3(s.randf_range(1.8, 4.6), R0 + 0.1, s.randf_range(-1.2, 3.2)); b.poutre(a, a + Vector3(s.randf_range(-1.4, 1.4), s.randf_range(0.0, 0.9), s.randf_range(-1.4, 1.4)), 0.1, 0.12 if q < 5 else 0.03)
	b.poutre(Vector3(2.2, R0 + 0.05, 0.6), Vector3(3.4, E1 + 0.6, -1.4), 0.13, 0.17); b.poutre(Vector3(5.9, 0.0, -2.2), Vector3(4.5, 2.7, -3.4), 0.12, 0.16)
	corps_de(h, b.maillage(bati(2.0, {"uv": true, "echelle": 0.55, "mousse": 0.2, "teinte": Color(0.62, 0.61, 0.6)})), "bois", false).layers |= COUCHE_DEDANS
	# couverture en rangs de tuiles : versant sud entier jusqu'à la cassure, reste du versant nord
	var tu := MondeMaille.new(); var lp := sqrt(1.0 + pente * pente); var pas := 0.29; var rangs := int((Z + 0.55) * lp / pas)
	for cote in [1.0, -1.0]:
		for k in rangs:
			var za := (Z + 0.55) - k * pas / lp; var zb := za - (pas + 0.03) / lp; var bord := 1.7 + bz.get_noise_2d(k * 2.3, 30.0) * 2.2 - k * 0.09
			if cote < 0.0: bord = -2.6 + bz.get_noise_2d(k * 2.9, 50.0) * 2.6 + k * 0.14
			var xa := -X - 0.32; var xx := xa
			while xx < bord:
				var xw := minf(bord, xx + 0.58); var y1: float = fy.call(za) + 0.075; var y2: float = fy.call(zb) + 0.035
				if s.randf() < (0.035 if cote > 0.0 else 0.12): xx = xw; continue
				var fl := bz.get_noise_2d(xx * 0.35, k * 0.12 + cote * 9.0) * 0.05; y1 += fl; y2 += fl
				var q := [Vector3(xx, y1, za * cote), Vector3(xx, y2, maxf(zb, 0.0) * cote), Vector3(xw, y2, maxf(zb, 0.0) * cote), Vector3(xw, y1, za * cote)]; var v0 := -k * pas; var uu := [Vector2(xx, v0), Vector2(xx, v0 - pas), Vector2(xw, v0 - pas), Vector2(xw, v0)]
				var ep := Vector3(0, -0.028, 0); var bs := [q[3] + ep, q[2] + ep, q[1] + ep, q[0] + ep]
				if cote < 0.0: q.reverse(); uu.reverse(); bs.reverse()
				tu.quad(q[0], q[1], q[2], q[3], uu[0], uu[1], uu[2], uu[3]); tu.quad(bs[0], bs[1], bs[2], bs[3], uu[3], uu[2], uu[1], uu[0])
				var e := [Vector3(xx, y1 - 0.028, za * cote), Vector3(xx, y1, za * cote), Vector3(xw, y1, za * cote), Vector3(xw, y1 - 0.028, za * cote)]; if cote < 0.0: e.reverse()
				tu.quad(e[0], e[1], e[2], e[3], uu[0], uu[0], uu[3], uu[3]); xx = xw
	for k in 8: var xk := -X - 0.3 + k * 0.62; tu.boite(Transform3D(Basis(Vector3.RIGHT, PI / 4), Vector3(xk, fy.call(0.0) + 0.0, 0)), Vector3(0.6, 0.17, 0.17))
	corps_de(h, tu.maillage(bati(4.0, {"uv": true, "echelle": 0.287, "mousse": 0.55})), "pierre", true)
	# dallage du rez-de-chaussée et seuil
	var d := MondeMaille.new(); d.boite(Transform3D(Basis(), Vector3(0, R0 - 0.35, 0)), Vector3(2 * (X - EP) + 0.1, 0.7, 2 * (Z - EP) + 0.1)); d.boite(Transform3D(Basis(), Vector3(-0.2, R0 - 0.36, Z - EP * 0.5 + 0.12)), Vector3(1.5, 0.7, EP + 0.55)); d.boite(Transform3D(Basis(), Vector3(-0.2, R0 - 0.47, Z + 0.62)), Vector3(1.9, 0.68, 0.6))
	corps_de(h, d.maillage(bati(0.0, {"echelle": 0.5, "teinte": Color(0.8, 0.74, 0.66), "mousse": 0.35})), "pierre")
	var rp := atan2(0.30, 1.05); bloc_collision(h, Transform3D(Basis(Vector3.RIGHT, rp), Vector3(-0.2, 0.105, Z + 0.93) + Basis(Vector3.RIGHT, rp) * Vector3(0, -0.1, 0)), Vector3(1.7, 0.2, 1.14), "pierre")          # le seuil se franchit sans sauter
	# l'intérieur ne reçoit pas toute la lumière du ciel : sonde fermée à ambiance propre
	for e in 2:
		var pr := ReflectionProbe.new(); pr.size = Vector3(5.8, 2.72, 2 * (Z - EP) + 0.3) if e == 0 else Vector3(5.0, 2.72, 2 * (Z - EP) + 0.3); pr.position = Vector3(1.0 - 2.9 if e == 0 else 3.4, R0 + 1.34, 0); if e == 1: pr.size.x = 3.4
		pr.interior = true; pr.ambient_mode = ReflectionProbe.AMBIENT_COLOR; pr.ambient_color = Color(0.60, 0.56, 0.52); pr.ambient_color_energy = 0.06 if e == 0 else 0.13; pr.update_mode = ReflectionProbe.UPDATE_ONCE; pr.box_projection = true; pr.max_distance = 30.0; pr.blend_distance = 0.35; pr.intensity = 0.4; pr.set_meta("e", pr.ambient_color_energy); sondes.append(pr); h.add_child(pr)
	# le jour entre par la porte et les fenêtres : une lampe douce avec ombres dans chaque ouverture, au lieu d'une ambiance uniforme
	for j: Array in jours:
		var vers := Vector3(sin(j[1]), 0, cos(j[1])); var l := SpotLight3D.new(); l.transform = Transform3D(Basis.looking_at(-vers + Vector3(0, -0.12, 0)), (j[0] as Vector3) + Vector3(0, 0.62, 0) - vers * (EP + 0.04)); l.light_color = Color(0.86, 0.90, 1.0); l.spot_range = 8.5; l.spot_angle = 78.0; l.spot_angle_attenuation = 0.7; l.spot_attenuation = 1.7; l.shadow_caster_mask = COUCHE_DEDANS; l.light_size = 0.35; l.light_specular = 0.25; l.light_volumetric_fog_energy = 0.0
		l.shadow_enabled = fenetres.size() < 3; l.shadow_blur = 2.5; l.shadow_bias = 0.06; l.distance_fade_enabled = true; l.distance_fade_begin = 26.0; l.distance_fade_length = 8.0; l.distance_fade_shadow = 16.0; l.set_meta("e", j[2]); l.light_energy = j[2]; h.add_child(l); fenetres.append(l)
	eboulis(h, R0); cheminee(h, fy.call(0.0))
	# mobilier abandonné
	var T := h.transform; var ici := func(nom: String, p: Vector3, r: float, o: Dictionary) -> void:
		var g := T * p; o["sol"] = g.y; o["portee"] = 45.0
		for mi: MeshInstance3D in pose(nom, Vector2(g.x, g.z), r, o).find_children("*", "MeshInstance3D", true, false): mi.layers |= COUCHE_DEDANS
	ici.call("wooden_crate_01", Vector3(-4.2, R0, 2.9), 0.3, {"matiere": "bois"}); ici.call("wooden_crate_01", Vector3(-4.15, R0 + 0.35, 2.85), 0.5, {"matiere": "bois"}); ici.call("Barrel_01", Vector3(-4.3, R0, -2.9), 1.0, {}); ici.call("cardboard_box_01", Vector3(-3.4, R0, 3.1), 0.7, {"matiere": "terre", "taille": 0.55}); ici.call("trashbag", Vector3(0.4, R0, 2.9), 2.0, {"matiere": "terre", "taille": 0.7})
	ici.call("plastic_monobloc_chair_01", Vector3(-2.4, R0, 0.2), 2.2, {"debout": true, "taille": 0.88}); ici.call("wooden_military_crate", Vector3(-4.2, E1, -1.4), 1.5, {"matiere": "bois"}); ici.call("cardboard_box_01", Vector3(-3.9, E1, 2.7), 0.2, {"matiere": "terre", "taille": 0.5}); ici.call("old_tyre", Vector3(-6.3, 0.0, 1.4), 0.0, {"taille": 0.66})
	reperes["maison"] = T * Transform3D(Basis(Vector3.UP, PI), Vector3(-0.6, R0, 1.2)); reperes["maison_etage"] = T * Transform3D(Basis(Vector3.UP, -PI / 2), Vector3(-3.0, E1, 0.6))

func cheminee(h: Node3D, faite: float) -> void:
	var m := MondeMaille.new(); m.boite(Transform3D(Basis(), Vector3(-4.55, faite * 0.5 + 0.35, -0.95)), Vector3(0.62, faite + 1.9, 0.9)); m.boite(Transform3D(Basis(), Vector3(-4.55, faite + 1.33, -0.95)), Vector3(0.78, 0.12, 1.06))
	corps_de(h, m.maillage(bati(0.0, {"echelle": 0.42, "mousse": 0.4})), "pierre")

func pierre_brute(graine: int) -> ArrayMesh:
	var g := RandomNumberGenerator.new(); g.seed = graine; var b := BoxMesh.new(); b.subdivide_width = 2; b.subdivide_height = 1; b.subdivide_depth = 2; b.size = Vector3(0.36, 0.19, 0.27); var a := b.get_mesh_arrays(); var v: PackedVector3Array = a[Mesh.ARRAY_VERTEX]; var dec := {}
	for i in v.size():
		var k := Vector3i(v[i] * 1000.0); if not dec.has(k): dec[k] = Vector3(g.randf_range(-1, 1), g.randf_range(-1, 1), g.randf_range(-1, 1)) * 0.022
		var arr := v[i].normalized() * 0.19; v[i] = v[i].lerp(arr, 0.22) + dec[k]
	a[Mesh.ARRAY_VERTEX] = v; var s := SurfaceTool.new(); s.create_from_arrays(a); s.deindex(); s.generate_normals(); s.generate_tangents(); return s.commit()

func eboulis(h: Node3D, r0: float) -> void:
	var ts := [[], [], []]; var g := RandomNumberGenerator.new(); g.seed = 41; var inv := h.transform.affine_inverse()
	for i in 620:
		var a := g.randf() * TAU; var r := pow(g.randf(), 0.75) * 4.0; var p := Vector3(4.9 + cos(a) * r, 0, -3.6 + sin(a) * r * 0.9); var dedans := absf(p.x) < 4.75 and absf(p.z) < 3.65
		if (absf(p.x) > 4.78 and absf(p.x) < 5.2 and p.z > -1.2 and p.z < 4.1) or (absf(p.z) > 3.6 and absf(p.z) < 4.2 and p.x < 3.4): continue
		if dedans and p.z < -2.2 and p.x < 3.9: continue
		var w := h.transform * p; var sol := r0 if dedans else (inv * Vector3(w.x, relief.hauteur(w.x, w.z), w.z)).y; var tas := maxf(0.0, 1.0 - r / 2.9); p.y = sol + tas * tas * 1.35 * g.randf_range(0.55, 1.0) + 0.05
		ts[i % 3].append(Transform3D(Basis.from_euler(Vector3(g.randf_range(-0.6, 0.6), g.randf() * TAU, g.randf_range(-0.6, 0.6))).scaled(Vector3.ONE * g.randf_range(0.45, 1.5)), p))
	for k in 3:
		var mm := MultiMesh.new(); mm.transform_format = MultiMesh.TRANSFORM_3D; mm.mesh = pierre_brute(k + 1); mm.instance_count = ts[k].size(); for i in ts[k].size(): mm.set_instance_transform(i, ts[k][i])
		var o := MultiMeshInstance3D.new(); o.multimesh = mm; o.material_override = bati(0.0, {"echelle": 0.55, "mousse": 0.55, "uv": true}); o.visibility_range_end = 90.0; if k == 2: o.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		h.add_child(o)
	var s := CylinderShape3D.new(); s.radius = 1.5; s.height = 1.0; var c := StaticBody3D.new(); c.set_meta("matiere", "pierre"); var cs := CollisionShape3D.new(); cs.shape = s; c.add_child(cs); c.position = Vector3(5.2, 0.4, -3.9); h.add_child(c)

# ------------------------------------------------------------------ camp
func camp() -> void:
	var c := MondeRelief.CAMP; var ici := func(x: float, z: float) -> Vector2: return c + Vector2(x, z)
	repere_tente = pose("sf_tente_militaire", ici.call(-2.0, 8.0), PI + 0.12, {"matiere": "terre", "maille": true, "incline": true, "dy": -0.06}).transform
	pose("sf_camion_ural", ici.call(9.5, 1.5), -0.5 + PI, {"maille": true, "incline": true})
	var F: Vector2 = ici.call(0.5, -1.0); pose("stone_fire_pit", F, 0.4, {"debout": true, "taille": 1.45, "matiere": "pierre", "dy": -0.05})
	var bu := MondeMaille.new(); bu.al.seed = 4; var base := sur(F)
	for i in 6: var a := i * TAU / 6.0 + 0.3; bu.poutre(Vector3(cos(a) * 0.5, 0.12, sin(a) * 0.5), Vector3(-cos(a) * 0.05, 0.42 + 0.03 * i, -sin(a) * 0.05), 0.085, 0.085)
	var bo := corps_de(self, bu.maillage(bati(2.0, {"uv": true, "echelle": 0.9, "teinte": Color(0.16, 0.13, 0.11), "mousse": 0.0, "brillant": 0.0})), "bois", false, 60.0); bo.position = base
	flammes(base + Vector3(0, 0.2, 0))
	var tb := pose("wooden_picnic_table", ici.call(-5.4, -0.6), 0.35, {"matiere": "bois", "maille": true, "taille": 2.4})
	reperes["radio"] = Transform3D(Basis(Vector3.UP, 0.35 - PI / 2), tb.position + Vector3(0, float(tb.get_meta("haut")), 0)); reperes["camp"] = Transform3D(Basis.looking_at(Vector3(0.25, 0, -1).normalized()), sur(ici.call(0.2, -3.2)))
	for q in [[2.9, 3.6, 0.2, 0], [2.95, 3.55, 0.35, 1], [4.3, 4.1, -0.3, 0], [3.4, 5.2, 1.4, 0], [-7.6, 3.4, 0.9, 0]]:
		var p: Vector2 = ici.call(q[0], q[1]); var o := {"matiere": "bois"}; if q[3] == 1: o["sol"] = relief.hauteur(p.x, p.y) + 0.445
		pose("wooden_military_crate", p, q[2], o)
	pose("wooden_crate_01", ici.call(-7.5, 2.2), 0.2, {"matiere": "bois"}); pose("wooden_crate_01", ici.call(2.3, -3.6), 1.1, {"matiere": "bois"})
	for q in [[15.0, -5.6, 0.0], [15.7, -5.1, 1.1], [15.1, -4.8, 2.0]]: pose("Barrel_01", ici.call(q[0], q[1]), q[2], {})
	pose("barrel_03", ici.call(-8.6, 4.2), 0.5, {"debout": true, "taille": 0.93}); pose("barrel_03", ici.call(6.0, -5.2), 0.5, {"debout": true, "taille": 0.93, "penche": Vector3(PI / 2 - 0.02, 0, 0), "dy": 0.31})
	pose("metal_jerrycan_green", ici.call(14.3, -5.7), 0.6, {}); pose("metal_jerrycan_green", ici.call(5.6, 4.4), 1.9, {}); pose("metal_jerrycan_green", ici.call(5.9, 4.7), 1.2, {})
	pose("plastic_monobloc_chair_01", ici.call(-1.6, -0.6), 1.35, {"debout": true, "taille": 0.88}); pose("plastic_monobloc_chair_01", ici.call(1.6, 1.0), 2.8, {"debout": true, "taille": 0.88})
	pose("old_tyre", ici.call(6.8, 5.0), 0.0, {"taille": 0.95}); pose("old_tyre", ici.call(6.85, 5.05), 0.6, {"taille": 0.95, "dy": 0.25}); pose("trashbag", ici.call(-8.4, 6.0), 0.0, {"taille": 0.75, "matiere": "terre"}); pose("trashbag", ici.call(-9.0, 5.6), 1.4, {"taille": 0.65, "matiere": "terre"})
	pose("cardboard_box_01", ici.call(4.6, 5.3), 0.4, {"taille": 0.6, "matiere": "terre"})
	for a: float in [-2.65, -2.2, -1.75, -0.97]: # abri de sacs en arc, en retrait du sentier : jointif, avec un seul passage d'environ 2,4 m vers le feu
		var p: Vector2 = ici.call(-2.5 + cos(a) * 7.6, 1.0 + sin(a) * 7.6); pose("bh_sacs_sable", p, -a - PI / 2.0, {"matiere": "terre", "taille": 3.5, "dy": -0.04})
	for i in 3: pose("concrete_road_barrier", ici.call(8.5 + i * 2.1, -9.6 + i * 0.7), -0.32, {"matiere": "pierre", "taille": 1.9})

func flammes(p: Vector3) -> void:
	for i in 4:
		var q := QuadMesh.new(); q.size = [Vector2(0.95, 1.15), Vector2(0.6, 0.85), Vector2(0.5, 1.35), Vector2(1.1, 0.7)][i]; q.center_offset = Vector3(0, q.size.y * 0.5 - 0.08, 0)
		var m := ShaderMaterial.new(); m.shader = load("res://monde/shaders/flamme.gdshader"); m.set_shader_parameter("graine", float(i) + 0.3); m.set_shader_parameter("force", [3.2, 4.0, 2.0, 2.6][i])
		var o := MeshInstance3D.new(); o.mesh = q; o.material_override = m; o.position = p + Vector3([0.0, 0.14, -0.1, 0.03][i], 0, [0.0, 0.08, 0.05, -0.08][i]); o.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF; o.visibility_range_end = 120.0; o.custom_aabb = AABB(Vector3(-1, -0.5, -1), Vector3(2, 3, 2)); add_child(o)
	feu = OmniLight3D.new(); feu.position = p + Vector3(0, 0.75, 0); feu.light_color = Color(1.0, 0.5, 0.17); feu.light_energy = 7.0; feu.omni_range = 13.0; feu.omni_attenuation = 1.35; feu.shadow_enabled = true; feu.shadow_blur = 1.6; feu.light_size = 0.15; feu.light_volumetric_fog_energy = 0.7; feu.distance_fade_enabled = true; feu.distance_fade_begin = 90.0; add_child(feu)
	add_child(particules(p + Vector3(0, 0.4, 0), 26, 2.6, "grain", {"teinte": Color(1.0, 0.45, 0.12), "force": 9.0}, 0.022, Vector3(0.25, 0.1, 0.25), Vector3(0.5, 1.6, -0.2), 0.7))
	add_child(particules(p + Vector3(0, 0.9, 0), 22, 6.0, "fumee", {}, 1.3, Vector3(0.12, 0.1, 0.12), Vector3(0.4, 1.0, -0.2), 0.25, 2.6))

func particules(p: Vector3, n: int, vie: float, sh: String, par: Dictionary, taille: float, boite: Vector3, v: Vector3, turb: float, grossir := 1.0) -> GPUParticles3D:
	var g := GPUParticles3D.new(); g.position = p; g.amount = n; g.lifetime = vie; g.preprocess = vie; g.randomness = 0.6; var m := ParticleProcessMaterial.new(); m.emission_shape = ParticleProcessMaterial.EMISSION_SHAPE_BOX; m.emission_box_extents = boite; m.gravity = Vector3.ZERO
	m.direction = v.normalized() if v.length() > 0.0 else Vector3.UP; m.spread = 25.0; m.initial_velocity_min = v.length() * 0.6; m.initial_velocity_max = v.length() * 1.2; m.turbulence_enabled = turb > 0.0; m.turbulence_noise_strength = turb; m.turbulence_noise_scale = 3.0; m.turbulence_influence_min = 0.03; m.turbulence_influence_max = 0.12; m.scale_min = 0.6; m.scale_max = 1.3
	if grossir != 1.0: var c := Curve.new(); c.max_value = grossir; c.add_point(Vector2(0, 0.35)); c.add_point(Vector2(1, grossir)); var ct := CurveTexture.new(); ct.curve = c; m.scale_curve = ct
	g.process_material = m; var q := QuadMesh.new(); q.size = Vector2.ONE * taille; var s := ShaderMaterial.new(); s.shader = load("res://monde/shaders/%s.gdshader" % sh); for k: String in par: s.set_shader_parameter(k, par[k])
	q.material = s; g.draw_pass_1 = q; g.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF; g.visibility_aabb = AABB(Vector3(-12, -4, -12), Vector3(24, 20, 24)); return g

var _t := 0.0
func _process(d: float) -> void:
	_t += d
	if feu: feu.light_energy = 7.0 * (1.0 - 0.3 * nuit) * (0.82 + 0.12 * sin(_t * 9.1) + 0.1 * sin(_t * 15.7 + 1.0) + 0.08 * sin(_t * 27.3)); feu.position.x = MondeRelief.CAMP.x + 0.5 + 0.03 * sin(_t * 11.0)
	if _allume > 0.0:
		for i in lampes.size(): lampes[i].light_energy = 2.4 * _allume * (0.93 + 0.05 * sin(_t * 7.3 + i * 2.0) + 0.03 * sin(_t * 17.0 + i))
		var b := pow(maxf(sin(_t * 3.4), 0.0), 6.0) * _allume; balise.light_energy = b * 1.6; balise.visible = b > 0.01; _mat_balise.emission_energy_multiplier = b * 6.0

# ------------------------------------------------------------------ nuit et pluie
## lampes-tempête (maison, ponton) et balise de chantier à pile sur le barrage de la route
func eclairage() -> void:
	_mat_lampe = ShaderMaterial.new(); _mat_lampe.shader = load("res://monde/shaders/lanterne.gdshader"); var base := "res://import/bh_lanterne/bh_lanterne_DefaultHDMaterial_"
	for k: Array in [["tex", "base.jpg"], ["nor", "normal.png"], ["orm", "orm.jpg"]]: _mat_lampe.set_shader_parameter(k[0], load(base + k[1]))
	var m := repere_maison * Vector3(-3.5, 0.24, 2.75); var q: Vector3 = (reperes["ponton"] as Transform3D) * Vector3(0.78, 0, -0.55)
	for p: Vector3 in [m, q]:
		var c := pose("bh_lanterne", Vector2(p.x, p.z), 0.6, {"taille": 0.34, "sol": p.y, "mat": _mat_lampe, "portee": 90.0, "collision": false})
		for mi: MeshInstance3D in c.find_children("*", "MeshInstance3D", true, false): mi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		var l := OmniLight3D.new(); l.position = p + Vector3(0, 0.24, 0); l.light_color = Color(1.0, 0.67, 0.36); l.omni_range = 9.0; l.omni_attenuation = 1.3; l.light_size = 0.04; l.shadow_enabled = true; l.shadow_blur = 1.5; l.light_volumetric_fog_energy = 0.8; l.visible = false
		l.distance_fade_enabled = true; l.distance_fade_begin = 85.0; l.distance_fade_length = 20.0; l.distance_fade_shadow = 24.0; add_child(l); lampes.append(l)
	var pts := relief.chemins[0]; var j := 1
	while pts[j].y < -24.0: j += 1
	var t := (pts[j] - pts[j - 1]).normalized(); var b := pts[j] + Vector2(-t.y, t.x) * -1.9; var haut := sur(b, 0.0)
	for n in get_children(): if str(n.name).contains("concrete_road_barrier") or (n is StaticBody3D and n.has_meta("haut") and Vector2(n.position.x, n.position.z).distance_to(b) < 0.3): haut = n.position + Vector3(0, float(n.get_meta("haut")), 0) if Vector2(n.position.x, n.position.z).distance_to(b) < 0.3 else haut
	var corps := BoxMesh.new(); corps.size = Vector3(0.16, 0.14, 0.09); var noir := StandardMaterial3D.new(); noir.albedo_color = Color(0.16, 0.12, 0.03); noir.roughness = 0.5; corps.material = noir; var o := MeshInstance3D.new(); o.mesh = corps; o.position = haut + Vector3(0, 0.07, 0); o.visibility_range_end = 60.0; add_child(o)
	var cy := CylinderMesh.new(); cy.top_radius = 0.085; cy.bottom_radius = 0.085; cy.height = 0.05; cy.radial_segments = 20; cy.rings = 1; _mat_balise = StandardMaterial3D.new(); _mat_balise.albedo_color = Color(0.7, 0.28, 0.03); _mat_balise.roughness = 0.2; _mat_balise.emission_enabled = true; _mat_balise.emission = Color(1.0, 0.42, 0.05); _mat_balise.emission_energy_multiplier = 0.0; cy.material = _mat_balise
	o = MeshInstance3D.new(); o.mesh = cy; o.transform = Transform3D(Basis(Vector3.RIGHT, PI / 2), haut + Vector3(0, 0.22, 0)); o.visibility_range_end = 200.0; add_child(o)
	balise = OmniLight3D.new(); balise.position = haut + Vector3(0, 0.34, 0); balise.light_color = Color(1.0, 0.45, 0.08); balise.omni_range = 9.0; balise.visible = false; balise.distance_fade_enabled = true; balise.distance_fade_begin = 90.0; add_child(balise)

func allumer(k: float) -> void:
	if k == _allume: return
	_allume = k; _mat_lampe.set_shader_parameter("force", k * 2.2)
	for l in lampes: l.visible = k > 0.0
	if k <= 0.0: balise.visible = false; _mat_balise.emission_energy_multiplier = 0.0

## appelé par paliers : ambiance des sondes de la maison, objets mouillés
func palier(clarte: float, pluie: float) -> void:
	for s in sondes: s.ambient_color_energy = float(s.get_meta("e")) * clarte; s.intensity = 0.4 * clarte
	for l in fenetres: l.light_energy = float(l.get_meta("e")) * clarte
	for a: BaseMaterial3D in _mouilles:
		var m: BaseMaterial3D = _mouilles[a]; var k := 1.0 - 0.2 * pluie; var c: Color = m.get_meta("c"); m.albedo_color = Color(c.r * k, c.g * k, c.b * k, c.a); m.roughness = float(m.get_meta("r")) * (1.0 - 0.35 * pluie)

func dans_maison(p: Vector3) -> bool:
	var q := repere_maison.affine_inverse() * p; return absf(q.x) < 4.86 and absf(q.z) < 3.74 and q.y > -0.5 and q.y < 3.1

## même volume que couvert() dans commun.gdshaderinc
func a_couvert(p: Vector3) -> bool:
	var q := repere_maison.affine_inverse() * p; var az := absf(q.z)
	if absf(q.x) < 5.5 and az < 4.55 and q.y > -1.0 and q.y < 5.65 + (4.1 - az) * 0.8:
		var b := 1.6 - (4.6 - az) * 0.35 if q.z > 0.0 else -2.4
		if q.y < 3.1 and az < 3.75: b = maxf(b, -0.95 if q.z < -2.45 else 1.9)
		if q.x < b: return true
	q = repere_tente.affine_inverse() * p
	return absf(q.x) < 3.3 and q.z > -5.1 and q.z < 4.3 and q.y > -1.0 and q.y < (3.9 - absf(q.x) * 0.48 if absf(q.x) < 2.4 else 2.75 - (absf(q.x) - 2.4) * 1.7)

# ------------------------------------------------------------------ route
func route() -> void:
	var pts := relief.chemins[0]; var i := 120; var tetes := []; var bois := []
	while i < pts.size() - 60:
		var p := pts[i]; var t := (pts[i + 1] - p).normalized(); var n := Vector2(-t.y, t.x); var q := p + n * 6.6
		if absf(q.y) < 235.0:
			var rot := atan2(-n.y, n.x) + PI / 2.0
			pose("poteau_elec_a", q, rot, {"matiere": "bois", "collision": false, "taille": 7.6, "dy": -0.35, "penche": Vector3(al.randf_range(-0.03, 0.03), 0, al.randf_range(-0.05, 0.05)), "portee": 300.0}); evites.append(Vector3(q.x, q.y, 2.5)); tetes.append(sur(q, 6.9)); bois.append(rot)
			bloc_collision(self, Transform3D(Basis(), sur(q, 2.0)), Vector3(0.26, 4.4, 0.26), "bois")
		i += 68
	var st := MondeMaille.new()
	for k in tetes.size() - 1:
		for f in 3:
			var la := Vector3(sin(bois[k] + PI / 2), 0, cos(bois[k] + PI / 2)) * (f - 1) * 0.5; var a: Vector3 = tetes[k] + la; var b: Vector3 = tetes[k + 1] + la; var prec := a
			if k == 3 and f == 1: b = a + (b - a) * 0.35; b.y = relief.hauteur(b.x, b.z) + 0.05           # câble rompu
			for s in range(1, 13): var u := s / 12.0; var p := a.lerp(b, u) - Vector3(0, 4.0 * u * (1.0 - u) * 1.0, 0); st.poutre(prec, p, 0.022, 0.022); prec = p
	var noir := StandardMaterial3D.new(); noir.albedo_color = Color(0.03, 0.03, 0.03); noir.roughness = 0.6; var o := corps_de(self, st.maillage(noir), "metal", false, 260.0); o.gi_mode = GeometryInstance3D.GI_MODE_DISABLED
	var axe := func(z: float) -> Array:
		for j in pts.size(): if pts[j].y > z: return [pts[j], (pts[j] - pts[j - 1]).normalized()]
		return [pts[0], Vector2(0, 1)]
	var ep := func(nom: String, z: float, lat: float, rot: float, ta: float) -> Vector2:
		var a: Array = axe.call(z); var p: Vector2 = a[0] + Vector2(-a[1].y, a[1].x) * lat; pose(nom, p, atan2(a[1].x, a[1].y) + rot, {"taille": ta, "maille": true, "incline": true, "portee": 200.0}); evites.append(Vector3(p.x, p.y, 3.5)); return p
	var pk: Vector2 = ep.call("sf_epave_pickup", 38.0, -1.2, 0.35, 5.3); ep.call("sf_epave_berline", 27.0, 1.7, 2.5, 4.3); ep.call("sf_epave_berline", -62.0, 2.4, -0.4, 4.3); ep.call("sf_epave_pickup", -12.0, -4.6, 0.8, 5.3)
	reperes["route"] = Transform3D(Basis.looking_at(Vector3(0.1, 0, -1).normalized()), sur(pk + Vector2(2.6, -2.8)))
	var r2 := pk + Vector2(2.6, -2.8); evites.append(Vector3(r2.x + 6.0, r2.y + 7.0, 5.0))          # caméra d'introduction et sa ligne de vue
	for k in 5: var v := r2 + Vector2(6, 7) * (k / 5.0); evites.append(Vector3(v.x, v.y, 3.5))
	for z in [-24.0, 52.0]:
		for k in 2: var a: Array = axe.call(z + k * 0.5); pose("concrete_road_barrier", a[0] + Vector2(-a[1].y, a[1].x) * (-1.9 + k * 2.3), atan2(a[1].x, a[1].y) + 0.1 * k, {"taille": 2.0, "matiere": "pierre"})
	pose("old_tyre", pk + Vector2(-2.4, 2.4), 0.4, {"taille": 0.7}); pose("metal_jerrycan_green", pk + Vector2(1.7, 1.2), 0.4, {}); pose("cardboard_box_01", pk + Vector2(1.9, -2.6), 0.4, {"taille": 0.6, "matiere": "terre"})

# ------------------------------------------------------------------ ponton
func ponton() -> void:
	var d := (MondeRelief.LAC - Vector2(-2, 41)).normalized(); d = d.rotated(-0.12); var a := Vector2(-2, 41)
	while relief.rive(a) > 2.6: a += d * 0.1
	var L := 15.0; var Y := 0.62; var m := MondeMaille.new(); m.al.seed = 12; var s := m.al; var base := Transform3D(Basis.looking_at(Vector3(d.x, 0, d.y)), Vector3(a.x, 0, a.y)); var u := 0.0
	while u < L:
		var l := s.randf_range(0.15, 0.2)
		if s.randf() > 0.04 or u < 1.0: m.boite(Transform3D(Basis(Vector3.UP, s.randf_range(-0.02, 0.02)) * Basis(Vector3.BACK, s.randf_range(-0.008, 0.008)), Vector3(s.randf_range(-0.05, 0.05), Y - 0.02, -u - l * 0.5)), Vector3(1.95 + s.randf_range(-0.07, 0.07), 0.042, l - 0.014))
		u += l
	for x in [-0.72, 0.72]: m.poutre(Vector3(x, Y - 0.13, 0.2), Vector3(x, Y - 0.13, -L), 0.1, 0.17)
	for k in 6:
		for x in [-0.95, 0.95]: var z := -1.2 - k * 2.72; m.poutre(Vector3(x, -4.6, z), Vector3(x + s.randf_range(-0.04, 0.04), Y + (0.55 if k in [2, 5] else 0.12), z + s.randf_range(-0.04, 0.04)), 0.16, 0.16)
		m.poutre(Vector3(-1.05, Y - 0.26, -1.2 - k * 2.72), Vector3(1.05, Y - 0.26, -1.2 - k * 2.72), 0.1, 0.13)
	var o := corps_de(self, m.maillage(bati(2.0, {"uv": true, "echelle": 0.55, "mousse": 0.3, "teinte": Color(0.72, 0.71, 0.7)})), "bois", false); o.transform = base
	bloc_collision(self, base * Transform3D(Basis(), Vector3(0, Y - 0.1, -L * 0.5)), Vector3(2.0, 0.2, L), "bois")
	bloc_collision(self, base * Transform3D(Basis(Vector3.RIGHT, 0.36), Vector3(0, Y - 0.38, 0.72)), Vector3(1.9, 0.2, 1.8), "terre")
	for k in 5: var g := base * Vector3(s.randf_range(-0.8, 0.8), 0, 0.35 + k * 0.14); pose("rock_moss_set_01" if false else "namaqualand_boulder_02", Vector2(g.x, g.z), s.randf() * 6.0, {"taille": 0.6, "matiere": "pierre", "dy": -0.12, "collision": false})
	var bq := base * Vector3(2.25, 0, -L + 3.4); pose("bh_barque", Vector2(bq.x, bq.z), base.basis.get_euler().y + 0.14, {"matiere": "bois", "maille": true, "sol": -0.24, "penche": Vector3(0.01, 0, 0.035)})
	reperes["ponton"] = base * Transform3D(Basis(), Vector3(0, Y, -L + 1.0)); evites.append(Vector3(a.x, a.y, 4.0))
	pose("wooden_crate_01", Vector2((base * Vector3(-0.5, 0, -L + 3.0)).x, (base * Vector3(-0.5, 0, -L + 3.0)).z), 0.5, {"matiere": "bois", "sol": Y})

# ------------------------------------------------------------------ falaises
func falaises() -> void:
	var mr := load("res://monde/cuit/rock_face_01_0.res") as ArrayMesh; var forme: Shape3D
	var f_c := "res://monde/cuit/rock_face_01_bloc.res"
	if ResourceLoader.exists(f_c): forme = load(f_c)
	else: forme = mr.create_convex_shape(true, true); ResourceSaver.save(forme, f_c)
	var src: Node3D = load("res://import/rock_face_01/rock_face_01.gltf").instantiate(); var mat: Material = (src.find_children("*", "MeshInstance3D", true, false)[0] as MeshInstance3D).mesh.surface_get_material(0); src.free(); var n := 0; var pris: Array[Vector2] = []
	var cand := []
	for i in 5000:
		var p := Vector2(al.randf_range(-190, 60), al.randf_range(-190, -20)); var nr := relief.normale(p.x, p.y); if nr.y < 0.80: cand.append([nr.y, p, nr])
	cand.sort_custom(func(x: Array, y: Array) -> bool: return x[0] < y[0])
	for q: Array in cand:
		var p: Vector2 = q[1]; if absf(relief.lire(p.x, p.y).r) < 6.5 or p.distance_to(MondeRelief.COLLINE) < 9.0: continue
		if pris.any(func(v: Vector2) -> bool: return v.distance_to(p) < 4.6): continue
		pris.append(p); n += 1; if n > 60: break
		var nr: Vector3 = q[2]; var h := Vector2(nr.x, nr.z).normalized(); var s := al.randf_range(0.9, 1.9); var o := MeshInstance3D.new(); o.mesh = mr; o.material_override = mat; var c := StaticBody3D.new(); c.set_meta("matiere", "pierre")
		c.transform = Transform3D(Basis(Vector3.UP, atan2(h.x, h.y) + al.randf_range(-0.3, 0.3)) * Basis(Vector3.RIGHT, -0.22), sur(p - h * 0.9 * s, -1.35 * s)); o.scale = Vector3.ONE * s; c.add_child(o); var cs := CollisionShape3D.new(); var fo := ConvexPolygonShape3D.new(); var pts: PackedVector3Array = forme.points
		for i in pts.size(): pts[i] *= s
		fo.points = pts; cs.shape = fo; c.add_child(cs); o.visibility_range_end = 220.0; add_child(c); evites.append(Vector3(p.x, p.y, 1.6 * s))
