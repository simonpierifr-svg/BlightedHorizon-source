class_name MondeVegetation extends Node3D
## Forêt, sous-bois et herbe. Trois versions par arbre : complète, allégée, panneau.
const T := 32.0
const NT := 16
const ARBRES: Array[String] = ["sapin_a", "sapin_b", "sapin_c", "sapin_haut", "sapin_jeune", "epicea", "pin_sylvestre", "bouleau_a", "bouleau_b", "arbre_mort_a", "pin_mort"]
const H: Array[float] = [13.0, 11.5, 9.5, 18.1, 4.5, 20.0, 16.79, 11.0, 14.0, 14.0, 11.0]
const RAYON: Array[float] = [0.26, 0.26, 0.22, 0.22, 0.07, 0.3, 0.2, 0.13, 0.16, 0.2, 0.14]
const ECH: Array = [[1.35, 1.85], [1.4, 1.9], [1.1, 1.7], [1.0, 1.4], [0.45, 1.1], [0.95, 1.3], [1.0, 1.35], [0.85, 1.25], [0.8, 1.2], [0.75, 1.1], [0.8, 1.2]]
## nom : [variantes, échelle min, max, portée, ombre, enfoncement, collision]
const SOUS: Dictionary = {
	"fern_02": [[0, 1], 0.8, 1.7, 46.0, false, 0.02, false], "ortie": [[0], 2.4, 4.0, 26.0, false, 0.01, false],
	"shrub_04": [[0, 1, 2, 3], 3.2, 7.5, 62.0, true, 0.02, false], "grass_medium_02": [[2, 3, 4], 1.0, 1.9, 24.0, false, 0.01, false],
	"dandelion_01": [[2, 3], 0.9, 1.5, 14.0, false, 0.0, false], "rock_moss_set_01": [[0, 1, 2, 3, 4, 5], 0.35, 1.3, 130.0, true, 0.0, true],
	"boulder_01": [[0], 0.7, 2.6, 130.0, true, 0.12, true], "tree_stump_01": [[0], 0.8, 1.2, 80.0, true, 0.0, true], "tree_stump_02": [[0], 0.8, 1.3, 80.0, true, 0.06, true],
	"dead_tree_trunk_02": [[0], 0.9, 1.4, 95.0, true, 0.05, true], "sf_tronc_tombe": [[0], 0.8, 1.15, 110.0, true, 0.08, true], "root_cluster_01": [[0], 0.6, 1.0, 80.0, true, 0.12, true]}

var relief: MondeRelief
var mats: Array[ShaderMaterial] = []     # tous ceux qui suivent la caméra
var arbres := {}                         # tuile -> espèce -> Array[Transform3D]
var niveaux: Array[Node3D] = []
var herbes: Array[MultiMeshInstance3D] = []; var feuilles: Array[MultiMeshInstance3D] = []
var mat_herbe: ShaderMaterial; var mat_feuilles: ShaderMaterial
var rayon_herbe := 40.0; var rayon_feuilles := 14.0
var portees := {"plein": 26.0, "leger": 72.0, "loin": 420.0}
var suivi := []                          # [matériau, début, fin, marge] en clés de portées
var noeuds := []                         # [noeud, clé de fin, facteur]
var nb_arbres := 0
var tuiles := {}                         # tuile -> {c, vu, l: Array[Grain]} : instances triées selon la distance
var _ordre: Array = []; var _ici := 0; var _dernier := Vector3(1e6, 0, 0)
const AVANCE := 3.5                      # mètres gardés en plus, le temps que le tri fasse le tour

## une espèce d'une tuile : seules les instances à portée restent dans le MultiMesh
class Grain:
	var o: MultiMeshInstance3D; var mm: MultiMesh; var src: PackedFloat32Array; var act: PackedFloat32Array; var pos := PackedVector2Array(); var ys := PackedFloat32Array(); var place := PackedInt32Array(); var qui := PackedInt32Array()
	var d0: Variant; var d1: Variant; var ray := 1.0; var haut := 1.0; var c: Vector3; var n := 0; var mini := 0.0; var maxi := 0.0
	func trier(p: Vector2) -> void:
		var change := false
		for i in pos.size():
			var d := pos[i].distance_to(p); var dedans := d > mini and d < maxi; var j := place[i]
			if dedans == (j >= 0): continue
			change = true
			if dedans: place[i] = n; qui[n] = i; copier(i * 12, n * 12, src); n += 1
			else: # la dernière prend la place libre : les autres ne bougent pas (vecteurs de mouvement du TAA)
				n -= 1; var k := qui[n]; place[i] = -1
				if k != i: qui[j] = k; place[k] = j; copier(k * 12, j * 12, src)
		if not change: return
		o.visible = n > 0
		if n == 0: return
		mm.buffer = act; mm.visible_instance_count = n
		var a := Vector3(1e9, 1e9, 1e9); var b := -a
		for s in n: var i := qui[s]; var v := Vector3(pos[i].x, ys[i], pos[i].y); a = a.min(v); b = b.max(v)
		o.custom_aabb = AABB(a - c - Vector3(ray, 1.0, ray), b - a + Vector3(ray * 2.0, haut + 1.5, ray * 2.0))
	func copier(a: int, b: int, s: PackedFloat32Array) -> void:
		for k in 12: act[b + k] = s[a + k]

func grain(k: Vector2i, o: MultiMeshInstance3D, ts: Array, d0: Variant, d1: Variant) -> void:
	var g := Grain.new(); g.o = o; g.mm = o.multimesh; g.src = g.mm.buffer; g.act = g.src.duplicate(); g.c = o.position; g.d0 = d0; g.d1 = d1; g.place.resize(ts.size()); g.place.fill(-1); g.qui.resize(ts.size()); var bb := g.mm.mesh.get_aabb(); var s := 0.0
	for t: Transform3D in ts: g.pos.append(Vector2(t.origin.x, t.origin.z)); g.ys.append(t.origin.y); s = maxf(s, t.basis.get_scale().y)
	g.ray = Vector2(maxf(absf(bb.position.x), absf(bb.end.x)), maxf(absf(bb.position.z), absf(bb.end.z))).length() * s + 0.5; g.haut = maxf(bb.end.y, 0.3) * s; g.o.visible = false
	tuiles.get_or_add(k, {"c": Vector2(o.position.x, o.position.z), "vu": Vector2(1e6, 0), "l": []}).l.append(g)

func trier_tuile(t: Dictionary, p: Vector2) -> bool:
	var loin: float = p.distance_to(t.c) - 24.0
	if loin > _portee_max and t.vu.distance_to(t.c) - 24.0 > _portee_max: return false
	if p.distance_to(t.vu) < 0.6: return false
	t.vu = p
	for g: Grain in t.l: g.trier(p)
	return true
var refs := {}          ## tuile -> où retrouver chaque arbre (abattage)
var _portee_max := 200.0
var facteur_sous := 1.0
var evites: Array[Vector3] = []          # x, z, rayon : lieux à garder libres

func sh(n: String) -> Shader: return load("res://monde/shaders/%s.gdshader" % n)

var _mod := {}
func modele(nom: String) -> ArrayMesh:
	if _mod.has(nom): return _mod[nom]
	var o: Node = load("res://import/%s/%s.gltf" % [nom, nom]).instantiate(); var m: MeshInstance3D = o.find_children("*", "MeshInstance3D", true, false)[0]
	var r: ArrayMesh = m.mesh; o.free(); _mod[nom] = r; return r

func matiere(src: BaseMaterial3D, feuille: bool, h: float, esp: String, ombre: bool) -> ShaderMaterial:
	var m := ShaderMaterial.new(); m.shader = sh("feuillage" if feuille else "tronc")
	m.set_shader_parameter("tex", src.albedo_texture); m.set_shader_parameter("nor", src.normal_texture); m.set_shader_parameter("hauteur", h); m.set_shader_parameter("ombre_seule", ombre)
	if feuille:
		if esp.begins_with("bouleau"): m.set_shader_parameter("teinte", Color(1.2, 0.95, 0.5) if esp == "bouleau_a" else Color(0.95, 1.0, 0.55)); m.set_shader_parameter("lueur", 0.9); m.set_shader_parameter("battement", 0.07); m.set_shader_parameter("volume", 0.5)
		elif esp == "fern_02": m.set_shader_parameter("teinte", Color(1.12, 0.86, 0.5)); m.set_shader_parameter("sature", 0.72); m.set_shader_parameter("souplesse", 0.03); m.set_shader_parameter("battement", 0.015); m.set_shader_parameter("volume", 0.35); m.set_shader_parameter("lueur", 0.8)
		elif esp in ["ortie", "shrub_04", "grass_medium_02", "dandelion_01"]: m.set_shader_parameter("teinte", {"shrub_04": Color(1.0, 0.72, 0.42), "ortie": Color(0.8, 0.85, 0.65)}.get(esp, Color(0.85, 0.82, 0.6))); m.set_shader_parameter("souplesse", 0.05); m.set_shader_parameter("battement", 0.012); m.set_shader_parameter("volume", 0.4); m.set_shader_parameter("lueur", 0.7)
		else: m.set_shader_parameter("teinte", {"epicea": Color(0.78, 0.86, 0.68), "pin_sylvestre": Color(0.86, 0.9, 0.72), "sapin_haut": Color(0.8, 0.82, 0.66)}.get(esp, Color(0.74, 0.78, 0.66))); m.set_shader_parameter("sature", 0.8)
	else:
		if esp == "epicea": m.set_shader_parameter("teinte", Color(0.62, 0.56, 0.5))
		if esp == "bouleau_a" or esp == "bouleau_b": m.set_shader_parameter("mousse", 0.3); m.set_shader_parameter("teinte", Color(0.72, 0.69, 0.64))
		if src.orm_texture if "orm_texture" in src else false: m.set_shader_parameter("orm", src.orm_texture); m.set_shader_parameter("a_orm", true)
		elif src.roughness_texture: m.set_shader_parameter("orm", src.roughness_texture); m.set_shader_parameter("a_orm", true)
	mats.append(m); return m

func est_feuille(m: BaseMaterial3D) -> bool: return m.transparency != BaseMaterial3D.TRANSPARENCY_DISABLED

func multi(mesh: Mesh, ts: Array, c: Vector3, perso: Array = []) -> MultiMeshInstance3D:
	var mm := MultiMesh.new(); mm.transform_format = MultiMesh.TRANSFORM_3D; mm.use_custom_data = perso.size() > 0; mm.mesh = mesh; mm.instance_count = ts.size()
	var b := PackedFloat32Array(); var pas := 16 if perso.size() else 12; b.resize(ts.size() * pas); var j := 0
	for i in ts.size():
		var t: Transform3D = ts[i]; var u := t.basis; var o3 := t.origin - c
		b[j] = u.x.x; b[j + 1] = u.y.x; b[j + 2] = u.z.x; b[j + 3] = o3.x; b[j + 4] = u.x.y; b[j + 5] = u.y.y; b[j + 6] = u.z.y; b[j + 7] = o3.y; b[j + 8] = u.x.z; b[j + 9] = u.y.z; b[j + 10] = u.z.z; b[j + 11] = o3.z
		if pas == 16: var k: Color = perso[i]; b[j + 12] = k.r; b[j + 13] = k.g; b[j + 14] = k.b; b[j + 15] = k.a
		j += pas
	mm.buffer = b
	var o := MultiMeshInstance3D.new(); o.multimesh = mm; o.position = c; o.gi_mode = GeometryInstance3D.GI_MODE_DISABLED; add_child(o)
	return o

func proche_evite(p: Vector2, r: float) -> bool:
	for e in evites: if Vector2(e.x, e.y).distance_to(p) < e.z + r: return true
	return false

func planter() -> void:
	var al := RandomNumberGenerator.new(); al.seed = MondeRelief.GRAINE + 11
	var nz := FastNoiseLite.new(); nz.seed = MondeRelief.GRAINE + 12; nz.frequency = 0.016; nz.fractal_octaves = 2
	var pas := 3.9; var n := int(504.0 / pas); var formes := {}
	for j in n:
		for i in n:
			var p := Vector2(i + al.randf(), j + al.randf()) * pas - Vector2(252, 252); var r := al.randf(); var r2 := al.randf(); var r3 := al.randf(); var r4 := al.randf()
			var q := relief.lire(p.x, p.y); var hh := relief.hauteur(p.x, p.y)
			var clair := 0.62 + 0.38 * smoothstep(-0.25, 0.3, nz.get_noise_2d(p.x * 1.7 - 77.0, p.y * 1.7 + 31.0))
			if r > q.b * 0.56 * clair or hh < 0.55 or proche_evite(p, 1.5): continue
			var nor := relief.normale(p.x, p.y)
			if nor.y < 0.76: continue
			var ab := absf(q.r)
			if ab < 2.0: continue
			var a := nz.get_noise_2d(p.x, p.y); var b := nz.get_noise_2d(p.x + 400.0, p.y - 90.0); var lac := relief.rive(p); var e := 0
			if r2 < 0.045: e = 9 if r3 < 0.55 else 10
			elif r2 < 0.15 or (q.b < 0.75 and r2 < 0.4): e = 4
			elif (b > 0.28 and r3 < 0.75) or (lac < 24.0 and r3 < 0.22) or r3 < 0.035: e = 7 if r4 < 0.5 else 8
			elif (hh > 17.0 and r3 < 0.55) or a > 0.42: e = 6
			elif a > 0.12: e = 5 if r3 < 0.55 else (3 if r3 < 0.8 else 0)
			elif a > -0.2: e = 0 if r3 < 0.42 else (3 if r3 < 0.9 else 1)
			else: e = 5 if r3 < 0.55 else (3 if r3 < 0.82 else (1 if r3 < 0.93 else 2))
			if ab < 3.4 and e in [0, 1, 2]: e = 3 if r4 < 0.6 else 4          # pas de branches basses en travers du sentier
			var s := lerpf(ECH[e][0], ECH[e][1], r4)
			var bz := Basis(Vector3.UP, al.randf() * TAU); bz = Basis(Vector3(al.randf_range(-1, 1), 0, al.randf_range(-1, 1)).normalized(), al.randf() * (0.12 if e >= 9 else 0.035)) * bz
			var y := hh - 0.05 - (1.0 - nor.y) * RAYON[e] * s * 3.0
			var t := Transform3D(bz.scaled(Vector3.ONE * s), Vector3(p.x, y, p.y)); var k := Vector2i(int((p.x + 256.0) / T), int((p.y + 256.0) / T))
			arbres.get_or_add(k, {}).get_or_add(e, []).append(t); nb_arbres += 1
	var pleins := []; var legers := []
	for e in ARBRES.size():
		var src := modele(ARBRES[e]); var p := ArrayMesh.new(); var l: ArrayMesh = load("res://monde/cuit/%s_leger.res" % ARBRES[e]).duplicate(); var o: ArrayMesh = load("res://monde/cuit/%s_ombre.res" % ARBRES[e]).duplicate(); p = src.duplicate()
		for s in src.get_surface_count():
			var bm: BaseMaterial3D = src.surface_get_material(s); var f := est_feuille(bm)
			var m := matiere(bm, f, H[e], ARBRES[e], false); suivi.append([m, "", "plein"]); p.surface_set_material(s, m)
			m = matiere(bm, f, H[e], ARBRES[e], false); suivi.append([m, "plein", "leger"]); l.surface_set_material(s, m)
			m = matiere(bm, f, H[e], ARBRES[e], true); suivi.append([m, "", "ombre"]); o.surface_set_material(s, m)
		pleins.append(p); legers.append([l, o])
	var quad := QuadMesh.new(); quad.size = Vector2(0.5, 1.0); quad.center_offset = Vector3(0, 0.5, 0)
	var mp: Array[ShaderMaterial] = []
	for k in 2:
		var m := ShaderMaterial.new(); m.shader = sh("panneau"); m.set_shader_parameter("tex", load("res://monde/textures/panneaux_a.png")); m.set_shader_parameter("nor", load("res://monde/textures/panneaux_n.png")); m.set_shader_parameter("ombre_seule", k == 1); mats.append(m); mp.append(m); suivi.append([m, "leger" if k == 0 else "ombre", "loin"])
	for k: Vector2i in arbres:
		var rf := {"grains": {}, "i0": {}, "panneaux": [], "formes": {}}; refs[k] = rf
		var c := Vector3((k.x + 0.5) * T - 256.0, 0, (k.y + 0.5) * T - 256.0); c.y = relief.hauteur(c.x, c.z); var tous := []; var perso := []
		for e: int in arbres[k]:
			var ts: Array = arbres[k][e]
			var o := multi(pleins[e], ts, c); o.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF; noeuds.append([o, "plein", 1.0, ""]); grain(k, o, ts, "", "plein")
			o = multi(legers[e][0], ts, c); o.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF; noeuds.append([o, "leger", 1.0, ""]); grain(k, o, ts, "plein", "leger")
			o = multi(legers[e][1], ts, c); o.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_SHADOWS_ONLY; noeuds.append([o, "ombre", 1.0, ""]); grain(k, o, ts, "", "ombre"); rf.grains[e] = tuiles[k].l.slice(-3); rf.i0[e] = tous.size()
			for t: Transform3D in ts:
				tous.append(Transform3D(Basis().scaled(Vector3.ONE * t.basis.get_scale().y * H[e]), t.origin)); perso.append(Color(e, fposmod(t.origin.x * 3.7, 1.0), fposmod(t.origin.z * 5.3, 1.0), 1.0 if e < 9 else 0.0))
		var bx := AABB(tous[0].origin - c, Vector3.ZERO)
		for t: Transform3D in tous: bx = bx.expand(t.origin - c + Vector3(0, t.basis.get_scale().y, 0)).expand(t.origin - c)
		for j in 2:
			var o := multi(quad, tous, c, perso); o.material_override = mp[j]; o.custom_aabb = bx.grow(4.0); o.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF if j == 0 else GeometryInstance3D.SHADOW_CASTING_SETTING_SHADOWS_ONLY
			noeuds.append([o, "loin" if j == 0 else "ombre_loin", 1.0, "leger" if j == 0 else "ombre"]); rf.panneaux.append(o)
		if maxf(absf(c.x), absf(c.z)) < 216.0:
			var corps := StaticBody3D.new(); corps.set_meta("matiere", "bois"); add_child(corps); corps.position = c; rf.corps = corps; var id := corps.create_shape_owner(corps)
			for e: int in arbres[k]:
				if e == 4: continue
				if not formes.has(e): var cy := CylinderShape3D.new(); cy.radius = RAYON[e] * (ECH[e][0] + ECH[e][1]) * 0.5; cy.height = 5.0; formes[e] = cy
				for t: Transform3D in arbres[k][e]:
					var pr := corps.create_shape_owner(corps); corps.shape_owner_add_shape(pr, formes[e]); corps.shape_owner_set_transform(pr, Transform3D(Basis(), t.origin - c + Vector3(0, 2.3, 0))); rf.formes.get_or_add(e, []).append(pr)
			corps.remove_shape_owner(id)

func brindilles() -> ArrayMesh:
	var al := RandomNumberGenerator.new(); al.seed = 5; var st := SurfaceTool.new(); st.begin(Mesh.PRIMITIVE_TRIANGLES)
	var tige := func(a: Vector3, d: Vector3, l: float, r: float) -> Vector3:
		var p := a; var prev := []; var v := 0.0
		for i in 5:
			var rr := r * (1.0 - i * 0.2); var an := []
			var cote := d.cross(Vector3.UP).normalized(); var ht := cote.cross(d).normalized()
			for k in 5: var w := k * TAU / 4.0; an.append([p + (cote * cos(w) + ht * sin(w)) * rr, (cote * cos(w) + ht * sin(w)), Vector2(k * 0.25, v)])
			if i > 0:
				for k in 4:
					for q in [prev[k], an[k], an[k + 1], prev[k], an[k + 1], prev[k + 1]]: st.set_normal(q[1]); st.set_uv(q[2]); st.add_vertex(q[0])
			prev = an; p += d * l / 4.0; v += l / 4.0; d = (d + Vector3(al.randf_range(-0.22, 0.22), al.randf_range(-0.05, 0.05), al.randf_range(-0.22, 0.22))).normalized()
		return p
	tige.call(Vector3(-0.8, 0.025, 0), Vector3(1, 0.01, 0.1).normalized(), 1.7, 0.022)
	tige.call(Vector3(-0.2, 0.03, 0.03), Vector3(0.7, 0.1, 0.6).normalized(), 0.75, 0.012); tige.call(Vector3(0.2, 0.03, 0.05), Vector3(0.8, 0.08, -0.6).normalized(), 0.6, 0.01)
	st.generate_tangents(); return st.commit()

func sous_bois() -> void:
	var al := RandomNumberGenerator.new(); al.seed = MondeRelief.GRAINE + 21
	var nz := FastNoiseLite.new(); nz.seed = MondeRelief.GRAINE + 22; nz.frequency = 0.045; nz.fractal_octaves = 2
	var pose := {}         # nom_variante -> tuile -> transforms
	var poser := func(nom: String, p: Vector2, couche: bool) -> void:
		var d: Array = SOUS[nom]; var nor := relief.normale(p.x, p.y); var s := lerpf(d[1], d[2], pow(al.randf(), 1.6)); var v: int = d[0][al.randi() % d[0].size()]
		var up := Vector3.UP.lerp(nor, 0.95 if couche else 0.4).normalized(); var b := Basis(Quaternion(Vector3.UP, up)) * Basis(Vector3.UP, al.randf() * TAU)
		var t := Transform3D(b.scaled(Vector3.ONE * s), Vector3(p.x, relief.hauteur(p.x, p.y) - d[5] * s, p.y))
		if proche_evite(p, 0.8) or (nom in ["sf_tronc_tombe", "dead_tree_trunk_02", "root_cluster_01"] and p.distance_to(Vector2(76.7, 58.9)) < 7.0): return          # passage départ-camp gardé libre
		pose.get_or_add("%s:%d" % [nom, v], {}).get_or_add(Vector2i(int((p.x + 256.0) / T), int((p.y + 256.0) / T)), []).append(t)
	for i in 30000:
		var p := Vector2(al.randf_range(-215, 215), al.randf_range(-215, 215)); var q := relief.lire(p.x, p.y); var hh := relief.hauteur(p.x, p.y); var r := al.randf(); var a := nz.get_noise_2d(p.x, p.y)
		if hh < 0.3 or absf(q.r) < 1.7 or absf(q.g) < 4.6: continue
		if relief.normale(p.x, p.y).y < 0.72: continue
		if a > 0.02 and q.b > 0.25 and r < 0.62: poser.call("fern_02", p, false)
		elif a < -0.3 and q.b < 0.8 and r < 0.5: poser.call("ortie", p, false)
		elif r > 0.90 and q.b < 0.95 or r > 0.972: poser.call("shrub_04", p, false)
		elif r > 0.66 and q.a > 0.45: poser.call("grass_medium_02", p, false)
		elif r > 0.64 and q.a > 0.45: poser.call("dandelion_01", p, true)
	for i in 1500:
		var p := Vector2(al.randf_range(-215, 215), al.randf_range(-215, 215)); var q := relief.lire(p.x, p.y); var hh := relief.hauteur(p.x, p.y); var r := al.randf(); var pente := relief.normale(p.x, p.y).y
		if absf(q.r) < 3.0 or absf(q.g) < 5.5 or hh < -0.6: continue
		if hh < 0.9 or pente < 0.86 or r < 0.34: poser.call("rock_moss_set_01" if al.randf() < 0.75 else "boulder_01", p, true)
		elif pente < 0.94 or q.b < 0.5: continue
		elif r < 0.5: poser.call("tree_stump_02", p, true)
		elif r < 0.56: poser.call("tree_stump_01", p, true)
		elif r < 0.7: poser.call("dead_tree_trunk_02", p, true)
		elif r < 0.84: poser.call("sf_tronc_tombe", p, true)
		elif r < 0.9: poser.call("root_cluster_01", p, true)
	if OS.get_cmdline_user_args().has("--chrono"): print("  semis ", Time.get_ticks_msec())
	for cle: String in pose:
		if OS.get_cmdline_user_args().has("--chrono"): print("  ", cle, " ", pose[cle].size(), " ", Time.get_ticks_msec())
		var nom := cle.get_slice(":", 0); var d: Array = SOUS[nom]; var mesh: ArrayMesh = load("res://monde/cuit/%s_%s.res" % [nom, cle.get_slice(":", 1)]).duplicate()
		var bm: BaseMaterial3D = modele(nom).surface_get_material(0); var f := est_feuille(bm); var m := matiere(bm, f, maxf(mesh.get_aabb().end.y, 0.1), nom, false)
		if not f: m.set_shader_parameter("souplesse", 0.0); m.set_shader_parameter("mousse", 0.0 if nom == "rock_moss_set_01" else 0.75); m.set_shader_parameter("pied", 0.0)
		suivi.append([m, "", d[3]]); mesh.surface_set_material(0, m)
		var forme: Shape3D = null; var tailles := {}
		if d[6]:
			var f_c := "res://monde/cuit/%s_bloc.res" % cle.replace(":", "_")
			if ResourceLoader.exists(f_c): forme = load(f_c)
			else: forme = mesh.create_convex_shape(true, true); ResourceSaver.save(forme, f_c)
		for k: Vector2i in pose[cle]:
			var c := Vector3((k.x + 0.5) * T - 256.0, 0, (k.y + 0.5) * T - 256.0); c.y = relief.hauteur(c.x, c.z); var ts: Array = pose[cle][k]
			var o := multi(mesh, ts, c); o.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_ON if d[4] else GeometryInstance3D.SHADOW_CASTING_SETTING_OFF; noeuds.append([o, d[3], 1.0, ""]); grain(k, o, ts, "", d[3])
			if forme:
				for t: Transform3D in ts:
					var s := t.basis.get_scale().x
					if s * mesh.get_aabb().size.y < 0.25: continue
					var co := StaticBody3D.new(); co.set_meta("matiere", "pierre" if nom.begins_with("rock") or nom.begins_with("boul") else "bois"); co.transform = Transform3D(t.basis.orthonormalized(), t.origin)
					var pal := roundi(log(s) * 6.0); var cs := CollisionShape3D.new()
					if not tailles.has(pal):
						var fo := ConvexPolygonShape3D.new(); var pts: PackedVector3Array = forme.points
						for i in pts.size(): pts[i] *= exp(pal / 6.0)
						fo.points = pts; tailles[pal] = fo
					cs.shape = tailles[pal]; co.add_child(cs); add_child(co)
	# branches tombées
	var br := brindilles(); var bs: BaseMaterial3D = modele("arbre_mort_a").surface_get_material(0); var mb := matiere(bs, false, 1.0, "branche", false); mb.set_shader_parameter("souplesse", 0.0); mb.set_shader_parameter("pied", 0.0); mb.set_shader_parameter("mousse", 0.35); br.surface_set_material(0, mb); suivi.append([mb, "", 30.0]); var par := {}
	for i in 9000:
		var p := Vector2(al.randf_range(-210, 210), al.randf_range(-210, 210)); var q := relief.lire(p.x, p.y)
		if q.b < 0.3 or relief.hauteur(p.x, p.y) < 0.4 or (absf(q.r) < 1.5 and al.randf() < 0.8) or proche_evite(p, 0.5): continue
		var b := Basis(Quaternion(Vector3.UP, relief.normale(p.x, p.y))) * Basis(Vector3.UP, al.randf() * TAU); par.get_or_add(Vector2i(int((p.x + 256.0) / T), int((p.y + 256.0) / T)), []).append(Transform3D(b.scaled(Vector3.ONE * al.randf_range(0.4, 1.5)), Vector3(p.x, relief.hauteur(p.x, p.y), p.y)))
	for k: Vector2i in par:
		var c := Vector3((k.x + 0.5) * T - 256.0, 0, (k.y + 0.5) * T - 256.0); c.y = relief.hauteur(c.x, c.z); var o := multi(br, par[k], c); o.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF; noeuds.append([o, 30.0, 1.0, ""]); grain(k, o, par[k], "", 30.0)

func touffe(brins: int, seg: int, k_larg: float) -> ArrayMesh:
	var al := RandomNumberGenerator.new(); al.seed = 3; var P := PackedVector3Array(); var N := PackedVector3Array(); var U := PackedVector2Array(); var W := PackedVector2Array(); var I := PackedInt32Array()
	for b in brins:
		var an := al.randf() * TAU; var d := Vector3(cos(an), 0, sin(an)); var o := Vector3(al.randf_range(-0.12, 0.12), 0, al.randf_range(-0.12, 0.12)); var ht := al.randf_range(0.18, 0.46); var pl := al.randf_range(0.06, 0.3); var l := al.randf_range(0.003, 0.0052) * k_larg; var lat := Vector3(-d.z, 0, d.x); var r := al.randf(); var i0 := P.size()
		for k in seg + 1:
			var t := float(k) / (seg + 1); var p := o + Vector3(0, ht * (t - 0.35 * t * t * t), 0) + d * pl * t * t
			for s in [-1.0, 1.0]: P.append(p); N.append(lat); U.append(Vector2(s * l * (1.0 - t * 0.5), t)); W.append(Vector2(r, 0))
		P.append(o + Vector3(0, ht * 0.65, 0) + d * pl); N.append(lat); U.append(Vector2(0, 1)); W.append(Vector2(r, 0))
		for k in seg: var a := i0 + k * 2; I.append_array([a, a + 1, a + 2, a + 1, a + 3, a + 2])
		I.append_array([i0 + seg * 2, i0 + seg * 2 + 1, i0 + seg * 2 + 2])
	var a := []; a.resize(Mesh.ARRAY_MAX); a[Mesh.ARRAY_VERTEX] = P; a[Mesh.ARRAY_NORMAL] = N; a[Mesh.ARRAY_TEX_UV] = U; a[Mesh.ARRAY_TEX_UV2] = W; a[Mesh.ARRAY_INDEX] = I
	var m := ArrayMesh.new(); m.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, a); return m

func feuille() -> ArrayMesh:
	var P := PackedVector3Array(); var N := PackedVector3Array(); var U := PackedVector2Array(); var I := PackedInt32Array(); var c := [[-0.042, 0.004], [-0.02, 0.019], [0.006, 0.024], [0.03, 0.012], [0.05, 0.0]]
	for q in c:
		for s in [-1.0, 1.0]: P.append(Vector3(q[1] * s, 0, q[0])); N.append(Vector3.UP); U.append(Vector2(q[1] * s * 20.0, q[0] * 10.0))
	for k in 4: var a := k * 2; I.append_array([a, a + 1, a + 2, a + 1, a + 3, a + 2])
	var a := []; a.resize(Mesh.ARRAY_MAX); a[Mesh.ARRAY_VERTEX] = P; a[Mesh.ARRAY_NORMAL] = N; a[Mesh.ARRAY_TEX_UV] = U; a[Mesh.ARRAY_INDEX] = I
	var m := ArrayMesh.new(); m.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, a); return m

const CEL := 8.0
func semer(tex_relief: Texture2D, tex_masque: Texture2D) -> void:
	for k in 2:
		var m := ShaderMaterial.new(); m.shader = sh("herbe" if k == 0 else "litiere"); m.set_shader_parameter("relief", tex_relief); m.set_shader_parameter("masque", tex_masque); mats.append(m)
		if k == 0: mat_herbe = m
		else: mat_feuilles = m
	herbes = cellules(touffe(9, 2, 1.0), touffe(7, 0, 1.5), mat_herbe, 44, 34, int(ceil(rayon_herbe / CEL)) + 1); feuilles = cellules(feuille(), feuille(), mat_feuilles, 44, 30, int(ceil(rayon_feuilles / CEL)) + 1)

func semis(mesh: Mesh, cote: int) -> MultiMesh:
	var mm := MultiMesh.new(); mm.transform_format = MultiMesh.TRANSFORM_3D; mm.mesh = mesh; mm.instance_count = cote * cote
	var al := RandomNumberGenerator.new(); al.seed = 9; var b := PackedFloat32Array(); b.resize(cote * cote * 12)
	for i in cote * cote:
		var j := i * 12; b[j] = 1.0; b[j + 5] = 1.0; b[j + 10] = 1.0; b[j + 3] = (i % cote + al.randf()) / cote * CEL; b[j + 11] = (i / cote + al.randf()) / cote * CEL
	mm.buffer = b; return mm

func cellules(pres: Mesh, loin: Mesh, mat: Material, cote: int, cote2: int, r: int) -> Array[MultiMeshInstance3D]:
	var res: Array[MultiMeshInstance3D] = []; var mm := semis(pres, cote); var demi := semis(loin, cote2)
	for z in range(-r, r + 1):
		for x in range(-r, r + 1):
			var c := MultiMeshInstance3D.new(); c.multimesh = mm; c.set_meta("mm", [mm, demi]); c.material_override = mat; c.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF; c.gi_mode = GeometryInstance3D.GI_MODE_DISABLED; c.set_meta("c", Vector2i(x, z)); add_child(c); res.append(c)
	return res

var _cel := Vector2i(9999, 9999)
func suivre(o: Vector3) -> void:
	for m in mats: m.set_shader_parameter("oeil", o)
	var ou := Vector2(o.x, o.z)
	if _ordre.is_empty(): _ordre = tuiles.values()
	if o.distance_to(_dernier) > 6.0: # téléportation, changement de caméra : tout d'un coup
		for t: Dictionary in _ordre: trier_tuile(t, ou)
	else:
		var fait := 0
		for i in 90:
			_ici = (_ici + 1) % _ordre.size()
			if trier_tuile(_ordre[_ici], ou): fait += 1
			if fait >= 5: break
	_dernier = o
	var c := Vector2i(floori(o.x / CEL), floori(o.z / CEL))
	if c == _cel: return
	_cel = c
	for l in [[herbes, rayon_herbe], [feuilles, rayon_feuilles]]:
		for n: MultiMeshInstance3D in l[0]:
			var k: Vector2i = c + n.get_meta("c"); var p := Vector3(k.x * CEL, 0, k.y * CEL); var d := Vector2(p.x + 4.0 - o.x, p.z + 4.0 - o.z).length()
			n.visible = d < l[1] + 10.0 and absf(p.x) < 240.0 and absf(p.z) < 240.0
			if not n.visible: continue
			var a := 1e9; var b := -1e9
			for q in [[0, 0], [8, 0], [0, 8], [8, 8], [4, 4]]: var y := relief.hauteur(p.x + q[0], p.z + q[1]); a = minf(a, y); b = maxf(b, y)
			n.position = p; n.custom_aabb = AABB(Vector3(-0.6, a - 0.8, -0.6), Vector3(9.2, b - a + 2.2, 9.2)); n.multimesh = n.get_meta("mm")[0 if d < l[1] * 0.4 else 1]
			if b < 0.05: n.visible = false

func portee(v: Variant) -> float:
	if v is String: return portees[v] if v != "" else 0.0
	return float(v) * facteur_sous * (0.5 if facteur_sous <= 0.5 and v <= 30.0 else 1.0)          # niveau bas : petites plantes et branches au plus près seulement

func regler(n: int) -> void:
	portees = [{"plein": 14.0, "leger": 40.0, "loin": 280.0, "ombre": 20.0, "ombre_loin": 42.0}, {"plein": 18.0, "leger": 52.0, "loin": 400.0, "ombre": 26.0, "ombre_loin": 80.0}, {"plein": 21.0, "leger": 62.0, "loin": 460.0, "ombre": 32.0, "ombre_loin": 120.0}, {"plein": 34.0, "leger": 90.0, "loin": 600.0, "ombre": 44.0, "ombre_loin": 150.0}][n]
	facteur_sous = [0.45, 0.75, 1.0, 1.4][n]
	for s in suivi: s[0].set_shader_parameter("portee", Vector2(portee(s[1]), portee(s[2]))); s[0].set_shader_parameter("marge", 6.0 if s[2] is String else maxf(3.0, portee(s[2]) * 0.18))
	for q in noeuds:
		var o: GeometryInstance3D = q[0]; o.visibility_range_end = portee(q[1]) + 23.0; o.visibility_range_begin = maxf(0.0, portee(q[3]) - 30.0) if q[3] != "" else 0.0
	_portee_max = 0.0; _dernier = Vector3(1e6, 0, 0)
	for t: Dictionary in tuiles.values():
		t.vu = Vector2(1e6, 0)
		for g: Grain in t.l: g.mini = -1.0 if g.d0 is String and g.d0 == "" else portee(g.d0) - 6.0 - AVANCE; g.maxi = portee(g.d1) + AVANCE; _portee_max = maxf(_portee_max, g.maxi)
	rayon_herbe = [18.0, 26.0, 38.0, 46.0][n]; rayon_feuilles = [6.0, 9.0, 13.0, 16.0][n]
	mat_herbe.set_shader_parameter("rayon", rayon_herbe); mat_herbe.set_shader_parameter("densite", [0.45, 0.7, 1.0, 1.0][n]); mat_feuilles.set_shader_parameter("rayon", rayon_feuilles); mat_feuilles.set_shader_parameter("densite", [0.3, 0.55, 0.8, 1.0][n])
	_cel = Vector2i(9999, 9999)
