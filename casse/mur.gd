class_name CasseMur
extends StaticBody3D
## Mur de moellons : deux parements de pierres, mortier au milieu, enduit sur les deux faces.
## Intact, il tient dans un seul maillage. Une zone touchée passe en détail : enduit percé, pierres une à une, vides réels.
const CU := 4
const CV := 7
const ENDUIT := 0.017
var ep := 0.42
var o := Vector2.ZERO; var d := Vector2.RIGHT; var n := Vector2.DOWN
var us := PackedFloat32Array(); var vs := PackedFloat32Array(); var nc := 0; var nr := 0
var ta := PackedFloat32Array(); var tb := PackedFloat32Array()
var etat := PackedByteArray(); var etat0 := PackedByteArray(); var pv := PackedFloat32Array(); var cout0 := PackedFloat32Array()
var casse: Node3D
var matiere: ShaderMaterial; var couche := 1
var impacts := {}          ## zone -> Array de [u, y, face, rayon]
var zones := {}            ## zone abîmée -> [enduit, pierres]
var _fond: MeshInstance3D
var _gardees := {}
var _formes := {}          ## zone -> propriétaires de formes
var _sales := {}; var _fond_sale := false; var _appui_sale := false; var retirees := 0

func preparer(a: Vector2, b: Vector2, normale: Vector2, sommet: Callable, trous: Array, e: float, mat: ShaderMaterial, calque := 1) -> void:
	ep = e; o = a; n = normale; matiere = mat; couche = calque; var L := a.distance_to(b); d = (b - a) / L; set_meta("matiere", "pierre"); name = "Mur"
	us = _niveaux(0.0, L, 0.34, trous, 0); nc = us.size() - 1
	for i in nc: ta.append(sommet.call(us[i] + 0.001)); tb.append(sommet.call(us[i + 1] - 0.001))
	var m := -1.0
	for i in nc: m = maxf(m, maxf(ta[i], tb[i]))
	vs = _niveaux(-0.6, m + 0.2, 0.19, trous, 2); nr = vs.size() - 1; etat.resize(nc * nr); pv.resize(nc * nr * 2)
	for j in nr: for i in nc:
		var um := (us[i] + us[i + 1]) * 0.5; var vm := (vs[j] + vs[j + 1]) * 0.5; var ici := vs[j] < minf(ta[i], tb[i]) - 0.02
		for t: Array in trous:
			if um > t[0] and um < t[1] and vm > t[2] and vm < t[3]: ici = false
		etat[j * nc + i] = 3 if ici else 0
		for k in 2: pv[(j * nc + i) * 2 + k] = lerpf(120.0, 250.0, _h(i, j, k))
	etat0 = etat.duplicate(); cout0 = _couts()
	_fond = MeshInstance3D.new(); _fond.layers = couche; _fond.gi_mode = GeometryInstance3D.GI_MODE_STATIC; add_child(_fond); _batir_fond()
	for c in _toutes(): _collision(c)

func _niveaux(a: float, b: float, pas: float, trous: Array, q: int) -> PackedFloat32Array:
	var r := [a, b]
	for t: Array in trous:
		for v: float in [t[q], t[q + 1]]:
			if v > a + 0.02 and v < b - 0.02 and not r.any(func(x: float) -> bool: return absf(x - v) < 0.004): r.append(v)
	var fixes := r.duplicate(); var v := a + pas
	while v < b:
		if not fixes.any(func(x: float) -> bool: return absf(x - v) < pas * 0.42): r.append(v)
		v += pas
	r.sort(); return PackedFloat32Array(r)

static func _h(i: int, j: int, k: int) -> float: return fposmod(sin(i * 12.9898 + j * 78.233 + k * 37.719) * 43758.5453, 1.0)
func pt(u: float, y: float, z: float) -> Vector3: var q := o + d * u - n * z; return Vector3(q.x, y, q.y)
func la(i: int, j: int) -> bool: return i >= 0 and j >= 0 and i < nc and j < nr and etat[j * nc + i] != 0
func la0(i: int, j: int) -> bool: return i >= 0 and j >= 0 and i < nc and j < nr and etat0[j * nc + i] != 0
func bit(i: int, j: int, k: int) -> bool: return i >= 0 and j >= 0 and i < nc and j < nr and (etat[j * nc + i] & (1 << k)) != 0
func zone(i: int, j: int) -> Vector2i: return Vector2i(i / CU, j / CV)
func _toutes() -> Array:
	var r := []
	for x in (nc + CU - 1) / CU: for y in (nr + CV - 1) / CV: r.append(Vector2i(x, y))
	return r
## hauteurs du dessus d'une case, à gauche et à droite
func hauts(i: int, j: int) -> Vector2:
	if not la0(i, j + 1) and vs[j + 1] > minf(ta[i], tb[i]) - 0.021: return Vector2(ta[i], tb[i])
	return Vector2(vs[j + 1], vs[j + 1])
func case_en(p: Vector3) -> Vector3i:          # repère du parent
	var q := Vector2(p.x, p.z) - o; var u := q.dot(d); var z := -q.dot(n); var i := clampi(us.bsearch(u) - 1, 0, nc - 1); var j := clampi(vs.bsearch(p.y) - 1, 0, nr - 1); return Vector3i(i, j, 0 if z < ep * 0.5 else 1)
func centre(i: int, j: int, k := -1) -> Vector3: return pt((us[i] + us[i + 1]) * 0.5, (vs[j] + vs[j + 1]) * 0.5, ep * (0.5 if k < 0 else 0.25 + 0.5 * k))

# ------------------------------------------------------------------ dégâts
func toucher(degats: float, point: Vector3, direction: Vector3, _os := "", force := 0.0) -> void:
	var inv := (get_parent() as Node3D).global_transform.affine_inverse(); var dir := (inv.basis * direction).normalized(); var p := inv * point; var c := case_en(p + dir * 0.03)
	var q := Vector2(p.x, p.z) - o; var z := -q.dot(n); var face := 0 if z < ep * 0.5 else 1
	if not la(c.x, c.y):
		var mieux := 1e9; var b := c
		for x in range(-1, 2): for y in range(-1, 2):
			if la(c.x + x, c.y + y): var dd := centre(c.x + x, c.y + y).distance_squared_to(p); if dd < mieux: mieux = dd; b = Vector3i(c.x + x, c.y + y, c.z)
		if mieux > 1.0: return
		c = b
	if not bit(c.x, c.y, c.z): c.z = 1 - c.z
	var contondant := force > 30.0; var nu := _champ(q.dot(d), p.y, face) > 0.0
	_ecailler(q.dot(d), p.y, face, (0.13 if contondant else 0.045) + sqrt(degats) * (0.011 if contondant else 0.0095))
	var vides := 0
	for w: Vector2i in [Vector2i(1, 0), Vector2i(-1, 0), Vector2i(0, 1), Vector2i(0, -1)]: if la0(c.x + w.x, c.y + w.y) and not la(c.x + w.x, c.y + w.y): vides += 1
	_entamer(c.x, c.y, c.z, degats * (1.0 if nu else 0.55) * (1.0 + vides * 0.25), dir * clampf(degats * 0.05, 0.6, 3.0))

func _entamer(i: int, j: int, k: int, degats: float, elan: Vector3) -> void:
	if not bit(i, j, k): return
	var x := (j * nc + i) * 2 + k; pv[x] -= degats
	if pv[x] <= 0.0: retirer(i, j, k, elan)

func souffle(p: Vector3, rayon: float, force: float) -> void:          # p : repère du parent
	var q := Vector2(p.x, p.z) - o; var u := q.dot(d); var z := -q.dot(n); var pres := 0 if z < ep * 0.5 else 1; var dz := maxf(0.0, maxf(-z, z - ep)); if dz > rayon: return
	var sens := Vector3(-n.x, 0, -n.y) * (1.0 if pres == 0 else -1.0); _ecailler(u, p.y, pres, (rayon - dz) * 0.48); _ecailler(u, p.y, 1 - pres, (rayon - dz) * 0.3)
	for j in nr: for i in nc:
		if etat[j * nc + i] == 0: continue
		var dd := Vector3((us[i] + us[i + 1]) * 0.5 - u, (vs[j] + vs[j + 1]) * 0.5 - p.y, dz).length(); if dd > rayon: continue
		var g := force * pow(1.0 - dd / rayon, 2.6) * lerpf(0.75, 1.25, _h(i, j, 5)); var tient := bit(i, j, pres); var elan := (centre(i, j) - p).normalized() * (2.0 + 6.0 * (1.0 - dd / rayon)) + sens * 1.5
		_entamer(i, j, pres, g, elan); _entamer(i, j, 1 - pres, g * (0.5 if tient else 1.0), elan)

func retirer(i: int, j: int, k: int, elan := Vector3.ZERO, muet := false) -> void:
	if not bit(i, j, k): return
	etat[j * nc + i] &= ~(1 << k); retirees += 1; _ecailler((us[i] + us[i + 1]) * 0.5, (vs[j] + vs[j + 1]) * 0.5, k, 0.245, false)
	for w: Vector2i in [Vector2i.ZERO, Vector2i(1, 0), Vector2i(-1, 0), Vector2i(0, 1), Vector2i(0, -1)]: if la0(i + w.x, j + w.y): _salir(zone(i + w.x, j + w.y))
	if etat[j * nc + i] == 0: _appui_sale = true
	if muet or casse == null: return
	casse.differer(_lancer.bind(i, j, k, elan, not bit(i, j, 1 - k)))

func _lancer(i: int, j: int, k: int, elan: Vector3, libre: bool) -> void:
	var vers := Vector3(n.x, 0, n.y) * (1.0 if k == 0 else -1.0)
	var v := elan if libre else vers * elan.length() * 0.45 + elan * 0.1; var m := MondeMaille.new(); var c := centre(i, j, k); var h := hauts(i, j); _pierre(m, i, j, k, h, 63, c)
	var g := (get_parent() as Node3D).global_transform
	casse.debris(m.brut(casse.mat_pierre), g * Transform3D(Basis(), c + vers * 0.02), g.basis * v, (us[i + 1] - us[i]) * (vs[j + 1] - vs[j]) * 430.0, "pierre", Vector3(absf(d.x) * (us[i + 1] - us[i]) + absf(n.x) * ep * 0.45, vs[j + 1] - vs[j], absf(d.y) * (us[i + 1] - us[i]) + absf(n.y) * ep * 0.45) * 0.86)
	casse.rompu(g * c, "pierre", 1.0)

# ------------------------------------------------------------------ enduit
func _champ(u: float, y: float, face: int) -> float:          # mètres à l'intérieur de la zone tombée, négatif au dehors
	var r := -1.0; var i := clampi(us.bsearch(u) - 1, 0, nc - 1); var j := clampi(vs.bsearch(y) - 1, 0, nr - 1)
	for x: Array in impacts.get(zone(i, j), []): if x[2] == face: r = maxf(r, x[3] - Vector2(x[0] - u, x[1] - y).length())
	return r

func _ecailler(u: float, y: float, face: int, r: float, fondre := true) -> void:
	if fondre: for l: Array in impacts.values(): for x: Array in l: # coups rapprochés : la plaque tombée s'agrandit
		if x[2] == face and Vector2(x[0] - u, x[1] - y).length() < x[3] * 0.6: u = lerpf(x[0], u, 0.35); y = lerpf(x[1], y, 0.35); r = minf(maxf(0.55, r), sqrt(x[3] * x[3] + r * r * 0.5)); l.erase(x); break
	var e := [u, y, face, r]; var m := r + 0.16
	for i in range(clampi(us.bsearch(u - m) - 1, 0, nc - 1) / CU, clampi(us.bsearch(u + m) - 1, 0, nc - 1) / CU + 1):
		for j in range(clampi(vs.bsearch(y - m) - 1, 0, nr - 1) / CV, clampi(vs.bsearch(y + m) - 1, 0, nr - 1) / CV + 1):
			var z := Vector2i(i, j); impacts.get_or_add(z, []).append(e); _salir(z)

func _salir(z: Vector2i) -> void:
	_sales[z] = true
	if not zones.has(z): zones[z] = []; _fond_sale = true
	if casse: casse.reveiller(self)

## appelé par Casse tant qu'il reste du travail ; rend vrai quand c'est fini
func travailler(t0: int, budget: int) -> bool:
	if _appui_sale: _appui_sale = false; _ecrouler(); casse.appuis_changes.emit()
	if _fond_sale: _fond_sale = false; _batir_fond()
	for z: Vector2i in _sales.keys():
		_sales.erase(z); _batir_zone(z); _collision(z)
		if Time.get_ticks_usec() - t0 > budget: break
	return _sales.is_empty() and not _appui_sale and not _fond_sale

# ------------------------------------------------------------------ appuis : ce qui n'est plus porté s'écroule
func _couts() -> PackedFloat32Array:
	var c := PackedFloat32Array(); c.resize(nc * nr); c.fill(99.0); var f: Array[int] = []
	for i in nc: if la(i, 0): c[i] = 0.0; f.append(i)
	var t := 0
	while t < f.size():
		var x := f[t]; t += 1; var i := x % nc; var j := x / nc; var b := c[x]
		for w in 4:
			var i2: int = i + [0, 1, -1, 0][w]; var j2: int = j + [1, 0, 0, -1][w]; if not la(i2, j2): continue
			var k: float = b + [0.0, 1.0, 1.0, 2.0][w]; var y: int = j2 * nc + i2
			if k < c[y] - 0.001: c[y] = k; f.append(y)
	return c

func _ecrouler() -> void:
	var c := _couts(); var l := []
	for x in c.size(): if etat[x] != 0 and c[x] > maxf(3.0, cout0[x] + 0.5): l.append(x)
	if l.is_empty(): return
	l.sort(); var s := 0
	for x: int in l: # les rangs du bas partent d'abord
		var i := x % nc; var j := x / nc; s += 1; var v := Vector3(n.x, 0, n.y) * randf_range(-0.7, 0.7)
		for k in 2: retirer(i, j, k, v + Vector3(0, -0.6, 0), s > 46)
	_appui_sale = false
	if casse: casse.effondrement((get_parent() as Node3D).global_transform * centre(l[l.size() / 2] % nc, l[l.size() / 2] / nc), l.size())

# ------------------------------------------------------------------ maillages
func _vers(m: MondeMaille, a: Vector3, b: Vector3, c: Vector3, e: Vector3, dehors: Vector3, r0 := Color.BLACK, r1 := Color(-1, 0, 0)) -> void:          # a-e en bas, b-c en haut
	if (c - a).cross(b - a).dot(dehors) < 0.0: m.quad(e, c, b, a, Vector2(), Vector2(), Vector2(), Vector2(), r0, r1)
	else: m.quad(a, b, c, e, Vector2(), Vector2(), Vector2(), Vector2(), r0, r1)

func _ruine(i: int, y: float) -> float: return clampf(1.0 - (minf(ta[i], tb[i]) - y) / 0.9, 0.0, 1.0)

## tranches d'origine : dessus, appuis, linteaux, tableaux
func _bords(m: MondeMaille, i: int, j: int) -> void:
	var h := hauts(i, j); var z0 := 0.0 if bit(i, j, 0) else ep * 0.5; var z1 := ep if bit(i, j, 1) else ep * 0.5; var a := us[i]; var b := us[i + 1]; var y := vs[j]; var dd := Vector3(d.x, 0, d.y)
	if not la0(i, j + 1): var r := Color(1.0 if h.x >= ta[i] - 0.01 else 0.0, 0, 0); _vers(m, pt(a, h.x, z0), pt(a, h.x, z1), pt(b, h.y, z1), pt(b, h.y, z0), Vector3.UP, r, r)
	if j > 0 and not la0(i, j - 1): _vers(m, pt(a, y, z0), pt(a, y, z1), pt(b, y, z1), pt(b, y, z0), Vector3.DOWN)
	if not la0(i - 1, j): _vers(m, pt(a, y, z0), pt(a, h.x, z0), pt(a, h.x, z1), pt(a, y, z1), -dd)
	if not la0(i + 1, j): _vers(m, pt(b, y, z0), pt(b, h.y, z0), pt(b, h.y, z1), pt(b, y, z1), dd)

func _batir_fond() -> void:
	var m := MondeMaille.new(); var N3 := Vector3(n.x, 0, n.y)
	for i in nc:
		var j := 0
		while j < nr:
			if not la(i, j) or zones.has(zone(i, j)): j += 1; continue
			var j0 := j; var fin := (j / CV + 1) * CV
			while j < mini(nr, fin) and la(i, j): _bords(m, i, j); j += 1
			var h := hauts(i, j - 1); var y0 := vs[j0]; var niv := [0.0, 1.0]; var bas := minf(ta[i], tb[i]) - 0.9
			if bas > y0 + 0.05 and bas < h.x - 0.05: niv = [0.0, (bas - y0) / (h.x - y0), 1.0]
			for k in 2:
				for s in niv.size() - 1:
					var a0 := lerpf(y0, h.x, niv[s]); var b0 := lerpf(y0, h.y, niv[s]); var a1 := lerpf(y0, h.x, niv[s + 1]); var b1 := lerpf(y0, h.y, niv[s + 1])
					_vers(m, pt(us[i], a0, k * ep), pt(us[i], a1, k * ep), pt(us[i + 1], b1, k * ep), pt(us[i + 1], b0, k * ep), N3 * (1.0 - 2.0 * k), Color(_ruine(i, a0), 0, 0), Color(_ruine(i, a1), 0, 0))
	_fond.visible = m.P.size() > 0
	if _fond.visible: _fond.mesh = m.brut(matiere)

func _batir_zone(z: Vector2i) -> void:
	var m := MondeMaille.new(); var q := MondeMaille.new(); var N3 := Vector3(n.x, 0, n.y); var im: Array = impacts.get(z, [])
	for j in range(z.y * CV, mini(nr, (z.y + 1) * CV)):
		for i in range(z.x * CU, mini(nc, (z.x + 1) * CU)):
			if not la(i, j): continue
			_bords(m, i, j); var h := hauts(i, j); var uc := Vector2((us[i] + us[i + 1]) * 0.5, (vs[j] + h.x) * 0.5); var dem := Vector2(us[i + 1] - us[i], h.x - vs[j]).length() * 0.5
			for k in 2:
				if not bit(i, j, k): continue
				var pres := im.filter(func(x: Array) -> bool: return x[2] == k and Vector2(x[0], x[1]).distance_to(uc) < x[3] + 0.15 + dem); var nu := false
				if pres.is_empty(): _vers(m, pt(us[i], vs[j], k * ep), pt(us[i], h.x, k * ep), pt(us[i + 1], h.y, k * ep), pt(us[i + 1], vs[j], k * ep), N3 * (1.0 - 2.0 * k), Color(_ruine(i, vs[j]), 0, 0), Color(_ruine(i, h.x), 0, 0))
				else:
					var A := maxi(1, roundi((us[i + 1] - us[i]) / 0.055)); var B := maxi(1, roundi((h.x - vs[j]) / 0.055)); var g := PackedFloat32Array(); var P := PackedVector3Array(); var tous := true
					for y in B + 1: for x in A + 1:
						var u := lerpf(us[i], us[i + 1], float(x) / A); var v := lerpf(vs[j], lerpf(h.x, h.y, float(x) / A), float(y) / B); var f := -0.15
						for e: Array in pres: f = maxf(f, e[3] - sqrt((e[0] - u) * (e[0] - u) + (e[1] - v) * (e[1] - v)))
						var t := clampf(0.5 + f / 0.3, 0.0, 1.0); g.append(t); P.append(pt(u, v, k * ep)); nu = nu or t > 0.28; tous = tous and t > 0.75
					if not tous:
						var s := A + 1; var N := N3 * (1.0 - 2.0 * k); var dh := N * 1.0; var i0 := m.P.size(); var sens := (P[s] - P[0]).cross(P[1] - P[0]).dot(dh) > 0.0
						for x in P.size(): m.P.append(P[x]); m.N.append(N); m.U.append(Vector2.ZERO); m.C.append(Color(_ruine(i, P[x].y), g[x], 0))
						for y in B: for x in A:
							var a := i0 + y * s + x; m.I.append_array([a, a + 1, a + s, a + 1, a + s + 1, a + s] if sens else [a, a + s, a + 1, a + 1, a + s, a + s + 1])
				# faces de pierre visibles : 1 devant, 2 derrière, 4 gauche, 8 droite, 16 bas, 32 haut
				var fa := 1 if nu else 0
				if not bit(i, j, 1 - k): fa |= 2
				if la0(i - 1, j) and not bit(i - 1, j, k): fa |= 4
				if la0(i + 1, j) and not bit(i + 1, j, k): fa |= 8
				if la0(i, j - 1) and not bit(i, j - 1, k): fa |= 16
				if la0(i, j + 1) and not bit(i, j + 1, k): fa |= 32
				if fa:
					var cle := (j * nc + i) * 128 + k * 64 + fa
					if not _gardees.has(cle): var g := MondeMaille.new(); _pierre(g, i, j, k, h, fa); _mortier(g, i, j, k, h, fa); _gardees[cle] = g
					var g: MondeMaille = _gardees[cle]; var i0 := q.P.size(); q.P.append_array(g.P); q.N.append_array(g.N); q.C.append_array(g.C)
					for x in g.I: q.I.append(x + i0)
	if zones[z].is_empty():
		for k in 2: var e := MeshInstance3D.new(); e.layers = couche; add_child(e); zones[z].append(e)
	for k in 2:
		var s: MondeMaille = [m, q][k]; var e: MeshInstance3D = zones[z][k]; e.visible = s.P.size() > 0
		if e.visible: e.mesh = s.brut(casse.perce(matiere) if k == 0 else casse.mat_pierre)

const TEINTES := [Color(0.135, 0.125, 0.108), Color(0.098, 0.096, 0.094), Color(0.155, 0.120, 0.085), Color(0.175, 0.142, 0.100), Color(0.078, 0.074, 0.070), Color(0.125, 0.090, 0.066), Color(0.160, 0.148, 0.126)]
## joint vertical du rang j entre les colonnes i-1 et i : décalé d'un rang sur l'autre
func _joint(i: int, j: int) -> float: return us[i] + ((0.07 if j % 2 == 0 else -0.07) + (_h(i, j, 9) - 0.5) * 0.05) * (1.0 if la0(i, j) and la0(i - 1, j) and us[i] - us[i - 1] > 0.24 and i + 1 < us.size() and us[i + 1] - us[i] > 0.24 else 0.0)

func _pierre(m: MondeMaille, i: int, j: int, k: int, h: Vector2, fa: int, moins := Vector3.ZERO) -> void:
	var ua := _joint(i, j) + 0.007; var ub := _joint(i + 1, j) - 0.007; var g := func(s: int) -> float: return _h(i * 3 + k, j * 7, s)
	if fa & 4: ua -= g.call(1) * 0.045 - 0.012
	if fa & 8: ub += g.call(2) * 0.045 - 0.012
	var ya: float = vs[j] + 0.006 + g.call(3) * 0.008; var yb: float = minf(h.x, h.y) - 0.006 - g.call(4) * 0.008; if yb - ya < 0.03 or ub - ua < 0.03: return
	var av: float = ENDUIT + g.call(5) * 0.014; var ar: float = ep * 0.5 - 0.012 - g.call(6) * 0.03; var c: float = 0.016 + 0.012 * g.call(7); var col: Color = TEINTES[int(g.call(8) * 6.99)]; var l: float = 0.8 + g.call(10) * 0.5; col = Color(col.r * l, col.g * l, col.b * l, 1.0)
	var an := []; var w := minf(0.05, minf(ub - ua, yb - ya) * 0.3)
	for r in 4: # quatre anneaux de huit points : bloc taillé aux arêtes rompues
		var s: float = [c, 0.0, 0.0, c][r]; var zz: float = [av, av + c, ar - c, ar][r]; if k == 1: zz = ep - zz
		var pts := [Vector2(ua + w, ya), Vector2(ub - w, ya), Vector2(ub, ya + w), Vector2(ub, yb - w), Vector2(ub - w, yb), Vector2(ua + w, yb), Vector2(ua, yb - w), Vector2(ua, ya + w)]; var a := PackedVector3Array(); var mil := Vector2(ua + ub, ya + yb) * 0.5
		for x in 8:
			var p: Vector2 = pts[x]; p += (mil - p).sign() * s; p += Vector2(_h(i + x * 5, j, k * 9 + r) - 0.5, _h(i, j + x * 5, k * 9 + r) - 0.5) * 0.030
			a.append(pt(p.x, p.y, zz + (_h(i + x, j + r, k) - 0.5) * 0.026) - moins)
		an.append(a)
	var cen: Vector3 = (an[0][0] + an[0][4] + an[3][0] + an[3][4]) * 0.25
	for r in 3: for x in 8:
		var y := (x + 1) % 8; var a: Vector3 = an[r][x]; var b: Vector3 = an[r + 1][x]; var e: Vector3 = an[r + 1][y]; var f: Vector3 = an[r][y]; _vers(m, a, b, e, f, (a + e) * 0.5 - cen, col, col)
	for r: int in [0, 3]:
		if r == 3 and not (fa & 2): continue
		var a: PackedVector3Array = an[r]; var de: Vector3 = (a[0] + a[4]) * 0.5 - cen
		_vers(m, a[0], a[1], a[2], a[3], de, col, col); _vers(m, a[0], a[3], a[4], a[7], de, col, col); _vers(m, a[4], a[5], a[6], a[7], de, col, col)

func _mortier(m: MondeMaille, i: int, j: int, k: int, h: Vector2, fa: int) -> void:
	var ua := _joint(i, j) + (0.014 if fa & 4 else 0.0); var ub := _joint(i + 1, j) - (0.014 if fa & 8 else 0.0); var ya := vs[j] + (0.014 if fa & 16 else 0.0); var ha := h - Vector2.ONE * (0.014 if fa & 32 else 0.0)
	var za := ENDUIT + 0.019; var zb := ep * 0.5 - (0.02 if fa & 2 else 0.0); if k == 1: za = ep - za; zb = ep - zb
	var c := Color(0.20, 0.165, 0.115, 0.0); var D := Vector3(d.x, 0, d.y); var N := Vector3(n.x, 0, n.y) * (1.0 - 2.0 * k); var p := [pt(ua, ya, za), pt(ua, ha.x, za), pt(ub, ha.y, za), pt(ub, ya, za), pt(ua, ya, zb), pt(ua, ha.x, zb), pt(ub, ha.y, zb), pt(ub, ya, zb)]
	if fa: _vers(m, p[0], p[1], p[2], p[3], N, c, c)
	if fa & 2: _vers(m, p[4], p[5], p[6], p[7], -N, c, c)
	if fa & 4: _vers(m, p[0], p[1], p[5], p[4], -D, c, c)
	if fa & 8: _vers(m, p[3], p[2], p[6], p[7], D, c, c)
	if fa & 16: _vers(m, p[0], p[3], p[7], p[4], Vector3.DOWN, c, c)
	if fa & 32: _vers(m, p[1], p[2], p[6], p[5], Vector3.UP, c, c)

# ------------------------------------------------------------------ collisions : rectangles pleins de chaque zone
func _collision(z: Vector2i) -> void:
	for x: int in _formes.get(z, []): remove_shape_owner(x)
	var l := []; var vu := {}; var i1 := mini(nc, (z.x + 1) * CU); var j1 := mini(nr, (z.y + 1) * CV)
	for i in range(z.x * CU, i1): for j in range(z.y * CV, j1):
		var e := etat[j * nc + i]; if e == 0 or vu.has(Vector2i(i, j)): continue
		var b := j
		while b + 1 < j1 and etat[(b + 1) * nc + i] == e and not vu.has(Vector2i(i, b + 1)): b += 1
		var h := hauts(i, b); var y1 := (h.x + h.y) * 0.5; var a := i
		while a + 1 < i1:
			var bon := true
			for y in range(j, b + 1): if etat[y * nc + a + 1] != e or vu.has(Vector2i(a + 1, y)): bon = false; break
			var h2 := hauts(a + 1, b) if bon else Vector2.ZERO
			if not bon or absf((h2.x + h2.y) * 0.5 - y1) > 0.03 or (b + 1 < j1 and etat[(b + 1) * nc + a + 1] == e): break
			a += 1
		for x in range(i, a + 1): for y in range(j, b + 1): vu[Vector2i(x, y)] = true
		var z0 := 0.0 if e & 1 else ep * 0.5; var z1 := ep if e & 2 else ep * 0.5; var s := BoxShape3D.new(); s.size = Vector3(us[a + 1] - us[i], y1 - vs[j], z1 - z0)
		var w := create_shape_owner(self); shape_owner_add_shape(w, s); shape_owner_set_transform(w, Transform3D(Basis(Vector3(d.x, 0, d.y), Vector3.UP, Vector3(d.x, 0, d.y).cross(Vector3.UP)), pt((us[i] + us[a + 1]) * 0.5, (vs[j] + y1) * 0.5, (z0 + z1) * 0.5))); l.append(w)
	_formes[z] = l

# ------------------------------------------------------------------ partie enregistrée
func etat_casse() -> String: return "" if retirees == 0 else Marshalls.raw_to_base64(etat)
func restaurer(s: String) -> void:
	if s == "": return
	var b := Marshalls.base64_to_raw(s); if b.size() != etat.size(): return
	for x in b.size(): for k in 2: if (etat[x] & (1 << k)) and not (b[x] & (1 << k)): retirer(x % nc, x / nc, k, Vector3.ZERO, true)
	_appui_sale = false
