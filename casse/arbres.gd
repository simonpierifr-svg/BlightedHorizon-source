class_name CasseArbres
extends Node3D
## Abattage : le tronc s'entaille, cède à la hauteur des coups, bascule à l'opposé et laisse une souche au bois clair.
class Tronc extends StaticBody3D:          # script posé sur le corps de collision de chaque tuile de forêt
	var vers: CasseArbres; var tuile := Vector2i.ZERO
	func toucher(d: float, p: Vector3, v: Vector3, _o := "", f := 0.0) -> void: vers.toucher_tuile(tuile, d * (0.3 if f > 30.0 else 1.0), p, v)
const SEUILS := [0.66, 0.33]
var casse: Casse; var veg: Node3D; var pv := {}; var tombes := {}; var _plaies := {}; var _rayons := {}; var _mats := {}

static func armer(c: Casse) -> void:
	for n: Node in c.monde.find_children("*", "", true, false):
		if not "refs" in n or not "arbres" in n: continue
		var a := CasseArbres.new(); a.name = "Arbres"; a.casse = c; a.veg = n; a.set_meta("cle", "arbres"); c.add_child(a); c.parts.append(a)
		for k: Vector2i in n.refs:
			if not n.refs[k].has("corps"): continue
			var b: StaticBody3D = n.refs[k].corps; b.set_script(Tronc); b.vers = a; b.tuile = k
		return

func _t(k: Vector2i, e: int, i: int) -> Transform3D: return veg.arbres[k][e][i]
func rayon(e: int, t: Transform3D) -> float: return veg.RAYON[e] * t.basis.get_scale().y

func toucher_tuile(k: Vector2i, d: float, p: Vector3, v: Vector3) -> void:
	var m := 1.2; var me := -1; var mi := -1
	for e: int in veg.refs[k].formes: for i in veg.arbres[k][e].size():
		var o := _t(k, e, i).origin; var l := Vector2(o.x - p.x, o.z - p.z).length(); if l < m and not tombes.has([k, e, i]): m = l; me = e; mi = i
	if me >= 0: entamer(k, me, mi, d, p, v)

func entamer(k: Vector2i, e: int, i: int, d: float, p: Vector3, v: Vector3) -> void:
	var c := [k, e, i]; if tombes.has(c): return
	var t := _t(k, e, i); var r := rayon(e, t); var tot := 190.0 + r * 2300.0; var av: float = pv.get(c, tot); var ap := av - d; pv[c] = ap
	var n := Vector3(-v.x, 0, -v.z).normalized() if Vector2(v.x, v.z).length() > 0.05 else Vector3.BACK
	for s: float in SEUILS: if av > tot * s and ap <= tot * s and d < tot: _plaie(c, t, e, clampf(p.y - t.origin.y, 0.3, 1.6), n, 1.0 - s)
	if ap <= 0.0: abattre(k, e, i, clampf(p.y - t.origin.y, 0.35, 1.3), -n)

## blessure : l'écorce saute et le bois clair apparaît, en creux de plus en plus large
func _plaie(c: Array, t: Transform3D, e: int, h: float, n: Vector3, g: float) -> void:
	var r := _ray(e, h / t.basis.get_scale().y) * t.basis.get_scale().y; var m := MondeMaille.new(); var x := n.cross(Vector3.UP); var A := 9; var H := 0.10 + 0.16 * g; var w := 0.5 + 0.65 * g; var bord := []; var creux := []
	for a in A:
		var q := a * TAU / A; var j := randf_range(0.75, 1.3); var ang := cos(q) * w * j; var y := sin(q) * H * j * (1.6 if absf(sin(q)) > 0.8 else 1.0); var dir := n * cos(ang) + x * sin(ang)
		bord.append(dir * r * 1.03 + Vector3(0, y, 0)); creux.append(dir * r * 1.02 * (1.0 + 0.02 * randf()) * 1.0 + Vector3(0, y * 0.55, 0))
	var f := n * r * 1.045
	for a in A: var b := (a + 1) % A; _tri(m, f, creux[a], creux[b], n); _tri(m, creux[a], bord[a], bord[b], n); _tri(m, creux[a], bord[b], creux[b], n)
	var o := MeshInstance3D.new(); o.mesh = m.brut(casse.interieur("bois")); o.position = t.origin + Vector3(0, h, 0); o.visibility_range_end = 45.0; add_child(o); _plaies.get_or_add(c, []).append(o)
	if not casse._restaure: casse.effets._lance("eclats", o.position + n * r, n, Color(0.6, 0.45, 0.28), 1.0); casse.bruit("bois", o.position, -3.0)

func _tri(m: MondeMaille, a: Vector3, b: Vector3, c: Vector3, de: Vector3) -> void:
	if (c - a).cross(b - a).dot(de) < 0.0: var z := b; b = c; c = z
	m.quad(a, b, c, c)

## rayon réel du fût à une hauteur du modèle
func _ray(e: int, y: float) -> float:
	var k := "%d_%d" % [e, roundi(y * 8.0)]
	if not _rayons.has(k):
		var s: ArrayMesh = load("res://monde/cuit/%s_leger.res" % veg.ARBRES[e]); var src: ArrayMesh = veg.modele(veg.ARBRES[e]); var b := AABB(); var pr := true
		for j in s.get_surface_count():
			if veg.est_feuille(src.surface_get_material(j)): continue
			for p: Vector3 in s.surface_get_arrays(j)[Mesh.ARRAY_VERTEX]:
				if absf(p.y - y) < 0.35 and Vector2(p.x, p.z).length() < veg.RAYON[e] * 1.7: b = AABB(p, Vector3.ZERO) if pr else b.expand(p); pr = false
		_rayons[k] = clampf((b.size.x + b.size.z) * 0.25, veg.RAYON[e] * 0.6, veg.RAYON[e] * 1.5) if not pr else veg.RAYON[e]
	return _rayons[k]

## tranche déchirée : cernes, puis fibres dressées
func _tranche(r: float, sens: float) -> ArrayMesh:
	var m := MondeMaille.new(); var A := 18; var an := []; var v := Vector3.UP * sens
	for c in 6: # anneaux alternés : bois de printemps clair, bois d'été sombre
		var l := []
		for a in A: var q := a * TAU / A; var k := r * (c + 1) / 6.0; l.append(Vector3(cos(q) * k, sens * (0.02 + 0.06 * sin(q * 3.0 + c) * (c + 1) / 6.0 + randf() * 0.025), sin(q) * k))
		an.append(l)
	for a in A: _tri(m, Vector3(0, 0.03 * sens, 0), an[0][a], an[0][(a + 1) % A], v)
	for c in 5: for a in A: var b := (a + 1) % A; _tri(m, an[c][a], an[c + 1][a], an[c + 1][b], v); _tri(m, an[c][a], an[c + 1][b], an[c][b], v)
	for x in 34: # échardes
		var q := randf() * TAU; var k := sqrt(randf()) * r * 0.94; var c := Vector3(cos(q) * k, 0, sin(q) * k); var h := randf_range(0.05, 0.16) + pow(randf(), 3.0) * 0.32; var l := randf_range(0.01, 0.028); var u := Vector3(cos(q + 1.5), 0, sin(q + 1.5)) * l; var w := Vector3(cos(q), 0, sin(q)) * l * 0.5; var p := c + v * h + Vector3(randf_range(-0.03, 0.03), 0, randf_range(-0.03, 0.03))
		for f: Array in [[c - u - w, c + u - w, -w], [c + u - w, c + u + w, u], [c + u + w, c - u + w, w], [c - u + w, c - u - w, -u]]: _tri(m, p, f[0], f[1], f[2])
	return m.brut(casse.interieur("bois"))

## le fût du modèle, limité à une plage de hauteur
func _vue(e: int, g: Vector2, feuilles: bool) -> MeshInstance3D:
	var src: ArrayMesh = veg.modele(veg.ARBRES[e]); var l: ArrayMesh = load("res://monde/cuit/%s_leger.res" % veg.ARBRES[e]) if feuilles else src; var o := MeshInstance3D.new(); var a := ArrayMesh.new(); var ms := []
	for s in l.get_surface_count():
		var f: bool = veg.est_feuille(src.surface_get_material(s)); if f and not feuilles: continue
		var m: ShaderMaterial = veg.matiere(src.surface_get_material(s), f, veg.H[e], veg.ARBRES[e], false); m.set_shader_parameter("portee", Vector2(0, 130)); m.set_shader_parameter("marge", 12.0); m.set_shader_parameter("souplesse", 0.0)
		if not f: m.set_shader_parameter("garder", g)
		ms.append(m); a.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, l.surface_get_arrays(s))
	o.mesh = a
	for s in ms.size(): a.surface_set_material(s, ms[s])
	o.gi_mode = GeometryInstance3D.GI_MODE_DISABLED; o.visibility_range_end = 140.0; return o

func _masquer(k: Vector2i, e: int, i: int) -> void:
	var rf: Dictionary = veg.refs[k]
	for g: Variant in rf.grains[e]:
		for x in 12: g.src[i * 12 + x] = 0.0
		if g.place[i] >= 0: g.copier(i * 12, g.place[i] * 12, g.src); g.mm.buffer = g.act
	for o: MultiMeshInstance3D in rf.panneaux: o.multimesh.set_instance_transform(rf.i0[e] + i, Transform3D(Basis().scaled(Vector3.ZERO), Vector3(0, -50, 0)))
	if rf.has("corps"): (rf.corps as StaticBody3D).shape_owner_set_disabled(rf.formes[e][i], true)

func abattre(k: Vector2i, e: int, i: int, h: float, vers: Vector3, direct := false) -> void:
	var c := [k, e, i]; if tombes.has(c): return
	var t := _t(k, e, i); tombes[c] = [snappedf(h, 0.01), snappedf(atan2(vers.x, vers.z), 0.01)]; _masquer(k, e, i)
	for o: Node in _plaies.get(c, []): o.queue_free()
	_plaies.erase(c); var ech := t.basis.get_scale().y; var H: float = veg.H[e] * ech; var r := _ray(e, h / ech) * ech; var pied := t.origin + Vector3(0, h, 0); var fe: bool = e < 9
	# souche
	var so := _vue(e, Vector2(-100, h), false); so.transform = t; add_child(so); var ts := MeshInstance3D.new(); ts.mesh = _tranche(r * 0.97, 1.0); ts.position = pied; ts.visibility_range_end = 60.0; add_child(ts)
	var cs := StaticBody3D.new(); cs.set_meta("matiere", "bois"); var cy := CylinderShape3D.new(); cy.radius = r; cy.height = h + 0.5; var k1 := CollisionShape3D.new(); k1.shape = cy; cs.add_child(k1); cs.position = t.origin + Vector3(0, (h - 0.5) * 0.5, 0); add_child(cs)
	# fût qui bascule autour de l'entaille
	var piv := Node3D.new(); piv.position = pied; add_child(piv); var fu := _vue(e, Vector2(h, 1000), fe or true); fu.transform = Transform3D(t.basis, -Vector3(0, h, 0)); piv.add_child(fu); var tr := MeshInstance3D.new(); tr.mesh = _tranche(r * 0.97, -1.0); tr.visibility_range_end = 60.0; piv.add_child(tr)
	var ax := Vector3.UP.cross(vers).normalized(); var fin := PI * 0.5 + 0.3; var M := casse.monde
	for s in range(2, int(H * 0.85)): var q := pied + vers * s; fin = minf(fin, PI * 0.5 - atan2(float(M.call("hauteur", q.x, q.z)) + r * 0.6 + 0.35 * clampf(s / 6.0, 0.0, 1.0) - pied.y, s))
	var l := Vector3.UP.rotated(ax, fin); var choc := Vector3.INF; var q2 := PhysicsRayQueryParameters3D.create(pied + vers * 0.8 + Vector3.UP * 0.5, pied + l * H * 0.8, 1); q2.hit_from_inside = false; var hit := get_world_3d().direct_space_state.intersect_ray(q2)
	if not hit.is_empty() and hit.collider is CasseMur: choc = hit.position
	if direct: piv.basis = Basis(ax, fin); _couche(piv, l, H, r); return
	casse.rompu(pied, "bois", 2.0); SonsJoueur.en_place(casse, "barricade/Break", pied, 4.0, 0.45, 110.0)
	var w := create_tween(); var T := 1.05 + sqrt(H) * 0.55; w.set_process_mode(Tween.TWEEN_PROCESS_PHYSICS)
	w.tween_method(func(x: float) -> void: piv.basis = Basis(ax, fin * (0.03 * x + 0.97 * pow(x, 3.4))), 0.0, 1.0, T)
	w.tween_callback(_impact.bind(piv, l, H, r, pied, ax, fin, choc))

func _impact(piv: Node3D, l: Vector3, H: float, r: float, pied: Vector3, ax: Vector3, fin: float, choc: Vector3) -> void:
	_couche(piv, l, H, r); var p := pied + l * H * 0.5
	for s in 4: casse.effets._lance("nuage", pied + l * H * (0.2 + 0.2 * s), Vector3.UP, Color(0.25, 0.2, 0.13, 0.5), 0.8)
	SonsJoueur.en_place(casse, "barricade/Break", p, 7.0, 0.36, 140.0); SonsJoueur.en_place(casse, "steps/Grass", p, 8.0, 0.4, 90.0); get_tree().call_group("infectes", "entendre", p, 70.0); casse._noter_nav(p); casse._noter_nav(pied + l * H * 0.25)
	var w := create_tween(); w.tween_method(func(x: float) -> void: if is_instance_valid(piv): piv.basis = Basis(ax, fin - sin(x * PI) * 0.018 * (1.0 - x)), 0.0, 1.0, 0.45)          # rebond
	if choc != Vector3.INF: casse.souffle(choc, 2.6, 900.0)
	for g: String in ["infectes", "joueur"]:
		for n: Node in get_tree().get_nodes_in_group(g):
			var y := n as Node3D; if y == null or not y.has_method("toucher"): continue
			var v := y.global_position - pied; var s := clampf(v.dot(l), 1.0, H * 0.9); var d := (v - l * s).length()
			if g == "joueur" and y.has_method("secouer") and d < 25.0: y.call("secouer", 0.9 * (1.0 - d / 25.0))
			if d < r + 0.9: y.call("toucher", 55.0 if g == "joueur" else 300.0, y.global_position + Vector3.UP, Vector3.DOWN, "", 12.0)

func _couche(piv: Node3D, l: Vector3, H: float, r: float) -> void:
	var b := StaticBody3D.new(); b.set_meta("matiere", "bois"); var s := BoxShape3D.new(); s.size = Vector3(r * 1.5, H * 0.62, r * 1.5); var c := CollisionShape3D.new(); c.shape = s; b.add_child(c); b.transform = Transform3D(piv.basis, piv.position + l * H * 0.31); add_child(b)

# ------------------------------------------------------------------ explosions, feu, sauvegarde
func _autour(p: Vector3, ray: float) -> Array:
	var l := []
	for k: Vector2i in veg.refs:
		var c := Vector2((k.x + 0.5) * veg.T - 256.0, (k.y + 0.5) * veg.T - 256.0)
		if c.distance_to(Vector2(p.x, p.z)) > veg.T + ray: continue
		for e: int in veg.refs[k].formes: for i in veg.arbres[k][e].size():
			var o := _t(k, e, i).origin; var d := Vector2(o.x - p.x, o.z - p.z).length()
			if d < ray and absf(o.y - p.y) < 6.0 and not tombes.has([k, e, i]): l.append([k, e, i, d])
	return l
func souffle(p: Vector3, ray: float, force: float) -> void: for a: Array in _autour(p, ray): var o := _t(a[0], a[1], a[2]).origin; entamer(a[0], a[1], a[2], force * pow(1.0 - a[3] / ray, 1.3), Vector3(o.x, o.y + 0.6, o.z), o - p)
func bruler(p: Vector3, ray: float, d: float) -> void: for a: Array in _autour(p, ray): var o := _t(a[0], a[1], a[2]).origin; entamer(a[0], a[1], a[2], d * 0.4, Vector3(o.x, o.y + 0.5, o.z), o - p)
func etat_casse() -> Variant:
	var l := []
	for c: Array in tombes: l.append([c[0].x, c[0].y, c[1], c[2], tombes[c][0], tombes[c][1]])
	return l
func restaurer(l: Array) -> void:
	for x: Array in l:
		var k := Vector2i(int(x[0]), int(x[1])); if veg.arbres.has(k) and veg.arbres[k].has(int(x[2])) and int(x[3]) < veg.arbres[k][int(x[2])].size(): abattre(k, int(x[2]), int(x[3]), x[4], Vector3(sin(x[5]), 0, cos(x[5])), true)
