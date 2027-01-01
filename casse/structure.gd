class_name CasseStructure
extends StaticBody3D
## Bois et tuiles d'un bâtiment, pièce par pièce : chaque tronçon a sa résistance et tient par ses voisins, les murs ou le sol.
class Piece:
	var e: int; var v0: int; var nv: int; var t: Transform3D; var s: Vector3; var g: int; var genre: String; var pv: float; var vive := true; var cout0 := 0.0; var libre := false; var b: AABB; var forme: int
	var portes: Array = []          ## [indice, coût] des pièces qu'elle soutient
	var murs: Array = []            ## [mur, i, j]
	var sols: Array = []
var pieces: Array[Piece] = []; var casse: Casse
var _mailles: Array = []; var _mats: Array = []; var _case := {}; var _sale := false; var _sols: Array = []; var _renvoi: Renvoi; var _groupes := 0; var _masque := 0; var cassees: Array[int] = []

## Plancher et escalier : dalles de collision retirées quand leurs planches ont disparu.
class Renvoi extends StaticBody3D:
	var vers: CasseStructure
	func toucher(a: float, p: Vector3, d: Vector3, o := "", f := 0.0) -> void: vers.toucher(a, p, d, o, f)

func _init() -> void:
	collision_layer = 512; collision_mask = 0; set_meta("matiere", "bois"); _renvoi = Renvoi.new(); _renvoi.vers = self; _renvoi.set_meta("matiere", "bois"); add_child(_renvoi)

func sol(t: Transform3D, s: Vector3) -> void:
	var a := maxi(1, roundi(s.x / 0.55)); var b := maxi(1, roundi(s.z / 0.6)); var f := BoxShape3D.new(); f.size = Vector3(s.x / a, s.y, s.z / b)
	for i in a: for j in b:
		var c := CollisionShape3D.new(); c.shape = f; c.transform = t * Transform3D(Basis(), Vector3((i + 0.5) * f.size.x - s.x * 0.5, 0, (j + 0.5) * f.size.z - s.z * 0.5)); _renvoi.add_child(c); _sols.append({"c": c, "b": (c.transform * AABB(-f.size * 0.5, f.size)).grow(0.03), "n": 0, "m": 0})

func ajouter(m: MondeMaille, mat: Material, genre: String, calque := 1) -> void:
	var o := MeshInstance3D.new(); o.mesh = m.maillage(mat); o.layers = calque; o.gi_mode = GeometryInstance3D.GI_MODE_STATIC; add_child(o); _mailles.append(o); _mats.append(mat)
	for x: Array in m.pieces:
		var p := Piece.new(); p.e = _mailles.size() - 1; p.v0 = x[0]; p.nv = x[1]; p.t = x[2]; p.s = x[3]; p.g = _groupes + x[4]; p.genre = genre
		var l := p.s; l[l.max_axis_index()] = 1.0; p.pv = 16.0 if genre == "tuile" else 28.0 + l.x * l.y * l.z * 7000.0
		p.b = p.t * AABB(-p.s * 0.5, p.s); var b := BoxShape3D.new(); b.size = p.s.max(Vector3.ONE * 0.03); p.forme = create_shape_owner(self); shape_owner_add_shape(p.forme, b); shape_owner_set_transform(p.forme, p.t); pieces.append(p)
	_groupes += m._groupe + 1

static func armer(c: Casse) -> void:
	for n: Node in c.lieux.find_children("*", "", true, false):
		if n is CasseStructure: n.casse = c; n.lier(); n.set_meta("cle", "structure"); c.parts.append(n); c.appuis_changes.connect(n._noter_appuis)
		elif n is CasseFenetre: n.casse = c; n.lier(); c.parts.append(n)

func _cases(b: AABB) -> Array:
	var r := []; var a := Vector3i((b.position / 0.7).floor()); var z := Vector3i((b.end / 0.7).floor())
	for x in range(a.x, z.x + 1): for y in range(a.y, z.y + 1): for k in range(a.z, z.z + 1): r.append(Vector3i(x, y, k))
	return r

func lier() -> void:
	for i in pieces.size(): for k: Vector3i in _cases(pieces[i].b.grow(0.03)): _case.get_or_add(k, []).append(i)
	var murs := get_parent().get_children().filter(func(n: Node) -> bool: return n is CasseMur)
	for i in pieces.size():
		var p := pieces[i]; var g := p.b.grow(0.035); var vu := {}
		for k: Vector3i in _cases(g): for j: int in _case[k] if _case.has(k) else []:
			if j == i or vu.has(j): continue
			vu[j] = true; var q := pieces[j]
			if not g.intersects(q.b): continue
			if q.g == p.g: p.portes.append([j, 1.0])                                    # même poutre
			elif p.genre == "tuile": if q.genre == "tuile": p.portes.append([j, 1.0])     # une tuile ne porte que ses voisines
			elif minf(p.s.x, minf(p.s.y, p.s.z)) > 0.035 or q.genre == "tuile" or minf(q.s.x, minf(q.s.y, q.s.z)) < 0.035: p.portes.append([j, 0.25])
		var ax := p.s.max_axis_index(); var v := Vector3.ZERO; v[ax] = p.s[ax] * 0.5 + 0.05
		for m: CasseMur in murs:
			for pt: Vector3 in [p.t * v, p.t.origin, p.t * -v]:
				var w := Vector2(pt.x, pt.z) - m.o; var u := w.dot(m.d); var z := -w.dot(m.n)
				if u < -0.05 or u > m.us[m.nc] + 0.05 or z < -0.06 or z > m.ep + 0.06: continue
				for dy: float in [0.0, -0.12]: var c := m.case_en(pt + Vector3(0, dy, 0)); if m.la(c.x, c.y) and not [m, c.x, c.y] in p.murs: p.murs.append([m, c.x, c.y])
		if p.b.position.y < 0.34: p.libre = true
		for s: Dictionary in _sols: if p.genre == "bois" and p.s[p.s.min_axis_index()] < 0.05 and s.b.intersects(p.b): s.n += 1; s.m += 1; p.sols.append(s)
	var c := _couts()
	for i in pieces.size(): pieces[i].cout0 = c[i]; if c[i] > 90.0: pieces[i].libre = true; pieces[i].cout0 = 0.0

func _couts() -> PackedFloat32Array:
	var c := PackedFloat32Array(); c.resize(pieces.size()); c.fill(99.0); var f: Array[int] = []
	for i in pieces.size():
		var p := pieces[i]
		if p.vive and (p.libre or p.murs.any(func(m: Array) -> bool: return m[0].la(m[1], m[2]))): c[i] = 0.0; f.append(i)
	var t := 0
	while t < f.size():
		var i := f[t]; t += 1
		for v: Array in pieces[i].portes:
			if pieces[v[0]].vive and c[i] + v[1] < c[v[0]] - 0.01: c[v[0]] = c[i] + v[1]; f.append(v[0])
	return c

func _noter_appuis() -> void: _sale = true; casse.reveiller(self)
func travailler(_t0: int, _b: int) -> bool:
	if not _sale: return true
	_sale = false; var c := _couts(); var n := 0
	for i in pieces.size():
		var p := pieces[i]
		if p.vive and c[i] > p.cout0 + 1.6:
			n += 1
			if n <= 40: _tomber(i)
			else: _cacher(i)
	return true

func _tomber(i: int) -> void:
	_cacher(i); casse.differer(_lancer.bind(i))

func _lancer(i: int) -> void:
	var p := pieces[i]; var g := (get_parent() as Node3D).global_transform
	casse.debris(_piece_entiere(p), g * p.t, Vector3(0, -0.4, 0), p.s.x * p.s.y * p.s.z * (1600.0 if p.genre == "tuile" else 550.0), p.genre, p.s * 0.96); casse._ruptures.append(g * p.t.origin); casse._noter_nav(g * p.t.origin)

func _cacher(i: int) -> void:
	var p := pieces[i]; if not p.vive: return
	p.vive = false; cassees.append(i); shape_owner_set_disabled(p.forme, true); var z := PackedByteArray(); z.resize(p.nv * 12); (_mailles[p.e].mesh as ArrayMesh).surface_update_vertex_region(0, p.v0 * 12, z)
	for s: Dictionary in p.sols: s.n -= 1; if s.n * 2 <= s.m: (s.c as CollisionShape3D).set_deferred("disabled", true)
	_sale = true; if casse: casse.reveiller(self)

# ------------------------------------------------------------------ dégâts
func _proche(p: Vector3) -> int:          # repère du parent
	var m := -1; var md := 0.45
	for i: int in _case.get(Vector3i((p / 0.7).floor()), []):
		var q := pieces[i]; if not q.vive: continue
		var l := (q.t.affine_inverse() * p).abs() - q.s * 0.5; var dd := l.max(Vector3.ZERO).length() + minf(0.0, maxf(l.x, maxf(l.y, l.z))) * 0.1
		if dd < md: md = dd; m = i
	return m

func toucher(degats: float, point: Vector3, direction: Vector3, _os := "", force := 0.0) -> void:
	var inv := (get_parent() as Node3D).global_transform.affine_inverse(); var i := _proche(inv * point)
	if i >= 0: _entamer(i, degats * (1.5 if force > 30.0 else 1.0), inv * point, (inv.basis * direction).normalized() * clampf(degats * 0.06, 1.0, 5.0))

func _entamer(i: int, degats: float, point: Vector3, elan: Vector3) -> void:
	var p := pieces[i]; if not p.vive: return
	p.pv -= degats
	if p.pv <= 0.0: rompre(i, point, elan)

func souffle(point: Vector3, rayon: float, force: float) -> void:
	var c := (get_parent() as Node3D).global_transform.affine_inverse() * point
	for i in pieces.size():
		var d := pieces[i].t.origin.distance_to(c); if d < rayon and pieces[i].vive: _entamer(i, force * pow(1.0 - d / rayon, 2.2), pieces[i].t.origin, (pieces[i].t.origin - c).normalized() * (3.0 + 7.0 * (1.0 - d / rayon)))

func bruler(point: Vector3, rayon: float, degats: float) -> void:
	var c := (get_parent() as Node3D).global_transform.affine_inverse() * point
	for i in pieces.size():
		var p := pieces[i]; if p.vive and p.genre == "bois" and Vector2(p.t.origin.x - c.x, p.t.origin.z - c.z).length() < rayon and p.t.origin.y > c.y - 0.3 and p.t.origin.y < c.y + 1.6: _entamer(i, degats, p.t.origin, Vector3.ZERO)

func rompre(i: int, point: Vector3, elan: Vector3) -> void:
	_cacher(i); casse.differer(_dechirer.bind(i, point, elan))

func _dechirer(i: int, point: Vector3, elan: Vector3) -> void:
	var p := pieces[i]; var g := (get_parent() as Node3D).global_transform; var c := g * p.t.origin
	if p.genre == "tuile": _eclater_tuile(p, g, elan)
	else:
		var ax := p.s.max_axis_index(); var z := clampf((p.t.affine_inverse() * point)[ax], -p.s[ax] * 0.3, p.s[ax] * 0.3); var L := p.s[ax]; var w := p.s; w[ax] = 0.0; var base := _base(ax); var s := Vector3(absf((base.inverse() * p.s).x), absf((base.inverse() * p.s).y), L)
		for k in 2: # deux bouts déchirés à l'endroit du coup
			var a := -L * 0.5 if k == 0 else z + 0.03; var b := z - 0.03 if k == 0 else L * 0.5; var l := b - a; if l < 0.06: continue
			casse.debris(troncon(Vector3(s.x, s.y, l), k == 1, k == 0, _mats[p.e]), g * p.t * Transform3D(base, base * Vector3(0, 0, (a + b) * 0.5)), g.basis * elan * randf_range(0.5, 1.0), s.x * s.y * l * 550.0, "bois", Vector3(s.x, s.y, l) * 0.95)
		for v: Array in p.portes: # la poutre voisine montre ses fibres arrachées
			var q := pieces[v[0]]; if q.g != p.g or not q.vive: continue
			var e := MeshInstance3D.new(); e.mesh = troncon(Vector3(s.x, s.y, 0.02), false, true, _mats[p.e]); var vers := (p.t.affine_inverse() * q.t.origin)[ax]; var bt := base if vers < 0.0 else base * Basis(Vector3.UP, PI); e.transform = p.t * Transform3D(bt, base * Vector3(0, 0, signf(vers) * L * 0.5)); e.visibility_range_end = 60.0; e.layers = _mailles[p.e].layers; add_child(e)
	casse.rompu(c, p.genre, 1.0)

static func _base(ax: int) -> Basis: return [Basis(Vector3.UP, PI * 0.5), Basis(Vector3.RIGHT, -PI * 0.5), Basis.IDENTITY][ax]          # z du tronçon le long de la pièce

func _piece_entiere(p: Piece) -> ArrayMesh:
	var m := MondeMaille.new(); m.al.randomize(); m.boite(Transform3D(), p.s); return m.maillage(_mats[p.e])

## Tronçon de bois dont un ou deux bouts sont éclatés en fibres ; le bois neuf apparaît dans la déchirure.
func troncon(s: Vector3, bout0: bool, bout1: bool, mat: Material) -> ArrayMesh:
	var a := MondeMaille.new(); var f := MondeMaille.new(); a.al.randomize(); a.boite(Transform3D(), s); var nx := clampi(roundi(s.x / 0.035), 2, 6); var ny := clampi(roundi(s.y / 0.05), 1, 4); var w := Vector2(s.x / nx, s.y / ny)
	for cote in 2:
		if not [bout0, bout1][cote]: continue
		var sg := -1.0 if cote == 0 else 1.0
		for x in nx: for y in ny:
			var l := randf_range(0.015, 0.06) + pow(randf(), 3.0) * 0.16; var c := Vector2((x + 0.5) * w.x - s.x * 0.5, (y + 0.5) * w.y - s.y * 0.5); var z0 := sg * (s.z * 0.5 - 0.004); var z1 := z0 + sg * l; var d := Vector2(randf_range(-0.3, 0.3) * w.x, randf_range(-0.3, 0.3) * w.y); var r := randf_range(0.08, 0.45)
			var A := []; var B := []
			for q: Vector2 in [Vector2(-1, -1), Vector2(1, -1), Vector2(1, 1), Vector2(-1, 1)]: A.append(Vector3(c.x + q.x * w.x * 0.5, c.y + q.y * w.y * 0.5, z0)); B.append(Vector3(c.x + d.x + q.x * w.x * 0.5 * r, c.y + d.y + q.y * w.y * 0.5 * r, z1))
			for k in 4:
				var n := (k + 1) % 4
				if sg > 0.0: f.quad(A[k], B[k], B[n], A[n])
				else: f.quad(A[n], B[n], B[k], A[k])
			if sg > 0.0: f.quad(B[0], B[3], B[2], B[1])
			else: f.quad(B[0], B[1], B[2], B[3])
	var m := a.maillage(mat)
	if f.P.size(): var t := f.maillage(casse.interieur("bois")); m.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, t.surface_get_arrays(0)); m.surface_set_material(1, casse.interieur("bois"))
	return m

func _eclater_tuile(p: Piece, g: Transform3D, elan: Vector3) -> void:
	var x := -p.s.x * 0.5
	while x < p.s.x * 0.5 - 0.03:
		var l := minf(randf_range(0.12, 0.28), p.s.x * 0.5 - x); var m := MondeMaille.new(); m.al.randomize(); var e := p.s.y * 0.5; var z := p.s.z * 0.5; var b := [Vector2(-l * 0.5, -z), Vector2(l * 0.5, -z + randf() * 0.08), Vector2(l * 0.5 - randf() * 0.05, z - randf() * 0.06), Vector2(-l * 0.5 + randf() * 0.04, z)]
		var H := []; var B := []
		for q: Vector2 in b: H.append(Vector3(q.x, e, q.y)); B.append(Vector3(q.x, -e, q.y))
		var u := m.al.randf() * 3.0; m.quad(H[3], H[0], H[1], H[2], Vector2(u, 0), Vector2(u, 0.29), Vector2(u + l, 0.29), Vector2(u + l, 0)); m.quad(B[0], B[3], B[2], B[1], Vector2(u, 0), Vector2(u, 0.29), Vector2(u + l, 0.29), Vector2(u + l, 0))
		for k in 4: var n := (k + 1) % 4; m.quad(H[k], B[k], B[n], H[n], Vector2(u, 0), Vector2(u, 0.03), Vector2(u + 0.1, 0.03), Vector2(u + 0.1, 0)); m.quad(H[n], B[n], B[k], H[k])
		casse.debris(m.maillage(_mats[p.e]), g * p.t * Transform3D(Basis(), Vector3(x + l * 0.5, 0, 0)), g.basis * elan * randf_range(0.4, 0.9), l * p.s.z * 0.028 * 1700.0, "tuile", Vector3(l, 0.03, p.s.z) * 0.95); x += l

func etat_casse() -> Variant: return cassees.duplicate()
func restaurer(l: Array) -> void:
	for i: Variant in l: if int(i) >= 0 and int(i) < pieces.size(): _cacher(int(i))
	_sale = false
