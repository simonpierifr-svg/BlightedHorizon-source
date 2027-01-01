class_name CasseObjets
extends RefCounted
## Arme les objets posés par MondeLieux.pose : règles de résistance, morceaux partagés, empilements, câbles des poteaux.

## balle / crosse : part du coup réellement encaissée ; feu : part de la chaleur ; fend : jeu du morceau à mi-résistance (radians) ; masse totale en kg
const REGLES := {
	"cardboard_box_01": {"gros": false, "pv": 15.0, "matiere": "carton", "masse": 1.5, "balle": 1.0, "crosse": 1.0, "feu": 3.0, "ampleur": 0.6},
	"trashbag": {"gros": false, "pv": 22.0, "matiere": "tissu", "dedans": "sac", "masse": 4.0, "balle": 1.0, "crosse": 0.5, "feu": 2.0, "ampleur": 0.6},
	"plastic_monobloc_chair_01": {"gros": false, "pv": 30.0, "matiere": "plastique", "masse": 3.0, "balle": 0.85, "crosse": 1.0, "feu": 1.5, "ampleur": 0.8},
	"wooden_crate_01": {"gros": false, "pv": 60.0, "matiere": "bois", "masse": 14.0, "balle": 0.9, "crosse": 1.0, "feu": 0.8, "ampleur": 1.0},
	"wooden_military_crate": {"gros": false, "pv": 80.0, "matiere": "bois", "masse": 20.0, "balle": 0.9, "crosse": 0.9, "feu": 0.7, "ampleur": 1.2},
	"metal_jerrycan_green": {"gros": false, "pv": 60.0, "matiere": "metal", "masse": 5.0, "balle": 0.7, "crosse": 0.5, "feu": 0.0, "ampleur": 0.8},
	"barrel_03": {"gros": false, "pv": 120.0, "matiere": "metal", "masse": 20.0, "balle": 0.6, "crosse": 0.5, "feu": 0.0, "ampleur": 1.2},
	"old_tyre": {"gros": false, "pv": 150.0, "matiere": "plastique", "dedans": "caoutchouc", "masse": 9.0, "balle": 0.5, "crosse": 0.25, "feu": 0.5, "ampleur": 0.8},
	"sf_tente_militaire": {"gros": true, "pv": 25.0, "matiere": "tissu", "masse": 120.0, "balle": 1.0, "crosse": 0.7, "feu": 1.0, "fend": 0.0, "ampleur": 0.9},
	"wooden_picnic_table": {"gros": true, "pv": 120.0, "matiere": "bois", "masse": 70.0, "balle": 0.75, "crosse": 0.9, "feu": 0.5, "fend": 0.03, "ampleur": 1.0},
	"bh_barque": {"gros": true, "pv": 120.0, "matiere": "bois", "masse": 180.0, "balle": 0.6, "crosse": 0.8, "feu": 0.4, "fend": 0.02, "ampleur": 1.0},
	"bh_sacs_sable": {"gros": true, "pv": 120.0, "matiere": "sable", "masse": 900.0, "balle": 0.3, "crosse": 0.3, "feu": 0.0, "fend": 0.03, "ampleur": 1.3},
	"poteau_elec_a": {"gros": true, "pv": 220.0, "matiere": "bois", "masse": 320.0, "balle": 0.5, "crosse": 0.45, "feu": 0.3, "fend": 0.02, "ampleur": 1.3, "bloc": true, "cables": true},
	"concrete_road_barrier": {"gros": true, "pv": 260.0, "matiere": "beton", "masse": 1900.0, "balle": 0.12, "crosse": 0.3, "feu": 0.0, "fend": 0.025, "ampleur": 1.6},
	"stone_fire_pit": {"gros": true, "pv": 300.0, "matiere": "pierre", "masse": 320.0, "balle": 0.16, "crosse": 0.35, "feu": 0.0, "fend": 0.03, "ampleur": 1.2},
	"sf_camion_ural": {"gros": true, "pv": 320.0, "matiere": "metal", "masse": 5200.0, "balle": 0.22, "crosse": 0.3, "feu": 0.0, "fend": 0.012, "ampleur": 1.4},
	"sf_epave_pickup": {"gros": true, "pv": 320.0, "matiere": "metal", "masse": 1500.0, "balle": 0.3, "crosse": 0.4, "feu": 0.0, "fend": 0.015, "ampleur": 1.3},
	"sf_epave_berline": {"gros": true, "pv": 320.0, "matiere": "metal", "masse": 1100.0, "balle": 0.34, "crosse": 0.45, "feu": 0.0, "fend": 0.015, "ampleur": 1.3},
	"Barrel_01": {"gros": false, "pv": 90.0, "matiere": "metal", "masse": 16.0, "balle": 1.0, "crosse": 1.0, "feu": 0.0, "ampleur": 1.0},
}
static var cables: CasseCables
static var _modeles := {}; static var _lots := {}; static var _brule := {}

static func armer(c: Casse) -> void:
	_lots.clear(); _modeles.clear(); _brule.clear(); cables = null
	var radio: Vector3 = c.lieux.reperes["radio"].origin if "reperes" in c.lieux and c.lieux.reperes.has("radio") else Vector3(1e6, 0, 0); var tous: Array[CasseObjet] = []; var poteaux: Array[CasseObjet] = []
	for corps: Node in c.lieux.get_children():
		if not corps is StaticBody3D or corps.get_script() != null or corps.get_child_count() == 0: continue
		var v := corps.get_child(0) as Node3D
		if v == null or v.scene_file_path == "": continue
		var nom := v.scene_file_path.get_file().get_basename()
		if not REGLES.has(nom) or nom == "Barrel_01": continue
		if nom == "wooden_picnic_table" and corps.global_position.distance_to(radio) < 2.0: continue          # la radio doit toujours rester en place
		var p: Vector3 = corps.global_position; corps.set_script(load("res://casse/objet.gd")); var o := corps as CasseObjet
		var l := lot(c, nom, v); o.preparer(c, REGLES[nom], l, v); o.mats = _matieres(c, v, l, REGLES[nom])
		for mi: MeshInstance3D in v.find_children("*", "MeshInstance3D", true, false): o.calques = mi.layers; o.portee = mi.visibility_range_end
		o.set_meta("cle", "o:%s:%d:%d:%d" % [nom, roundi(p.x * 10.0), roundi(p.y * 10.0), roundi(p.z * 10.0)]); o.add_to_group("casse"); c.parts.append(o); tous.append(o)
		if nom == "poteau_elec_a": poteaux.append(o)
		elif not REGLES[nom].gros: o.add_to_group("poses")
	# empilements : ce qui repose sur un objet cassable retombera avec lui
	for a in tous:
		var ba := a.global_transform * a.bornes
		for b in tous:
			if a == b or b.regle.gros or absf(a.global_position.x - b.global_position.x) > 3.0 or absf(a.global_position.z - b.global_position.z) > 3.0: continue
			if absf(b.global_position.y - ba.end.y) < 0.12 and ba.grow(0.05).has_point(Vector3(b.global_position.x, ba.end.y, b.global_position.z)): a.portes.append(b)
	if not poteaux.is_empty(): cables = CasseCables.new(); cables.armer(c, poteaux)
	modele("Barrel_01")

## maillages et enveloppes d'un modèle découpé
static func modele(nom: String) -> Dictionary:
	if _modeles.has(nom): return _modeles[nom]
	var s: Node = (load("res://casse/modeles/%s.glb" % nom) as PackedScene).instantiate(); var j: Array = JSON.parse_string(FileAccess.get_file_as_string("res://casse/modeles/%s.json" % nom)); var l := []
	var par := {}
	for m: MeshInstance3D in s.find_children("*", "MeshInstance3D", true, false): par[str(m.name)] = m.mesh
	for i in j.size():
		var p := PackedVector3Array(); var q: Array = j[i].p
		for k in range(0, q.size(), 3): p.append(Vector3(q[k], q[k + 1], q[k + 2]))
		var c: Array = j[i].c; l.append([par["m%d" % i], Vector3(c[0], c[1], c[2]), p])
	s.free(); _modeles[nom] = {"l": l}; return _modeles[nom]

## version à l'échelle d'un modèle, dans le repère du corps : partagée entre objets identiques
static func lot(_c: Casse, nom: String, v: Node3D) -> Dictionary:
	var cle := nom + str(v.transform.basis.x.snappedf(0.001), v.transform.basis.y.snappedf(0.001))
	if _lots.has(cle): return _lots[cle]
	var b := v.transform.basis; var d := {"base": b, "mailles": [], "centres": [], "points": [], "formes": [], "reduites": [], "boites": [], "parts": [], "voisins": [], "sol": [], "bornes": AABB()}; var vt := 0.0; var bo := AABB()
	for x: Array in modele(nom).l:
		var p := PackedVector3Array(); var r := PackedVector3Array(); var c: Vector3 = v.transform * (x[1] as Vector3); var bb := AABB(c, Vector3.ZERO)
		for q: Vector3 in x[2]: var w := b * q; p.append(w); r.append(w * 0.88); bb = bb.expand(c + w)
		var f := ConvexPolygonShape3D.new(); f.points = p; var g := ConvexPolygonShape3D.new(); g.points = r; var s := bb.size.max(Vector3.ONE * 0.03); var vol := s.x * s.y * s.z; vt += vol
		bo = bb if d.mailles.is_empty() else bo.merge(bb)
		d.mailles.append(x[0]); d.centres.append(c); d.points.append(p); d.formes.append(f); d.reduites.append(g); d.boites.append(bb); d.parts.append(vol)
	d.bornes = bo; var bas := bo.position.y + maxf(0.07, bo.size.y * 0.06)
	for i in d.parts.size():
		d.parts[i] /= vt; var l: Array[int] = []; var a: AABB = (d.boites[i] as AABB).grow(0.02)
		for j in d.parts.size(): if j != i and a.intersects(d.boites[j]): l.append(j)
		d.voisins.append(l)
		if (d.boites[i] as AABB).position.y < bas: d.sol.append(i)
	_lots[cle] = d; return d

static func _matieres(c: Casse, v: Node3D, l: Dictionary, r: Dictionary) -> Array:
	var m := {}; var premier: Material = null
	for mi: MeshInstance3D in v.find_children("*", "MeshInstance3D", true, false):
		for s in mi.mesh.get_surface_count(): var a := mi.mesh.surface_get_material(s); var x := mi.get_active_material(s); m[a.resource_name if a else ""] = x; premier = premier if premier else x
	m["dedans"] = c.interieur(r.get("dedans", r.matiere)); m["fer"] = c.interieur("fer"); var t := []
	for a: Mesh in l.mailles:
		var e := []
		for s in a.get_surface_count(): var q := a.surface_get_material(s); e.append(m.get(q.resource_name if q else "", premier))
		t.append(e)
	return t

## tôles d'un fût qui vient d'exploser (appelé par jeu/fut.gd)
static func eclats(f: Node3D) -> void:
	var c := Casse.moi
	if c == null or not _modeles.has("Barrel_01") or f.get_child_count() == 0: return
	var v := f.get_child(0) as Node3D; var l := lot(c, "Barrel_01", v); var ms := _matieres(c, v, l, REGLES["Barrel_01"]); var o: Vector3 = l.bornes.get_center() * Vector3(1, 0.3, 1)
	for i in l.mailles.size():
		var e := []
		for m: Material in ms[i]:
			if m is BaseMaterial3D: # peinture brûlée
				if not _brule.has(m): var n: BaseMaterial3D = m.duplicate(); n.albedo_color = n.albedo_color * Color(0.3, 0.26, 0.24); n.roughness = 0.95; _brule[m] = n
				e.append(_brule[m])
			else: e.append(m)
		var d: Vector3 = f.global_basis * ((l.centres[i] as Vector3) - o).normalized()
		c.debris(l.mailles[i], f.global_transform * Transform3D(Basis(), l.centres[i]), d * randf_range(4.0, 8.5) + Vector3.UP * randf_range(2.0, 5.5), 1.8, "metal", Vector3.ZERO, l.reduites[i], e, l.base)
