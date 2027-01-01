class_name CasseCables
extends RefCounted
## Câbles électriques : tous dans un seul maillage. Quand un poteau cède, ses deux portées en sortent et pendent du voisin resté debout.
const PAR_PORTEE := 3 * 12 * 24          ## sommets d'une portée : 3 fils, 12 tronçons, 24 sommets
var casse: Casse; var poteaux: Array[CasseObjet] = []; var fil: MeshInstance3D; var _a := []; var _tombees := {}

func armer(c: Casse, p: Array[CasseObjet]) -> void:
	casse = c; poteaux = p; var blocs := []
	for n in c.lieux.get_children():
		if n is MeshInstance3D and is_equal_approx(n.visibility_range_end, 260.0): fil = n
		elif n is StaticBody3D and n.get_child_count() == 1 and n.get_child(0) is CollisionShape3D and n.get_child(0).shape is BoxShape3D and (n.get_child(0).shape as BoxShape3D).size.is_equal_approx(Vector3(0.26, 4.4, 0.26)): blocs.append(n)
	# la collision du fût était un bloc à part : elle passe sur le poteau
	for o in poteaux:
		for b: StaticBody3D in blocs:
			if Vector2(b.position.x - o.position.x, b.position.z - o.position.z).length() > 0.1: continue
			var s := CollisionShape3D.new(); s.shape = b.get_child(0).shape; o.add_child(s); s.global_transform = b.global_transform; b.free(); blocs.erase(b); break
	if fil and fil.mesh.surface_get_array_len(0) == PAR_PORTEE * (p.size() - 1): _a = fil.mesh.surface_get_arrays(0)
	elif fil: push_warning("câbles : découpe inattendue, laissés en place"); fil = null

func tete(k: int, f: int) -> Vector3: var o := poteaux[k]; var x := o.global_basis.x; x.y = 0.0; return casse.lieux.sur(Vector2(o.position.x, o.position.z), 6.9) + x.normalized() * (f - 1) * 0.5

func couper(o: CasseObjet) -> void:
	var k := poteaux.find(o); var neuf := false
	if fil == null or k < 0 or _tombees.has("p%d" % k): return
	_tombees["p%d" % k] = true; var noir := fil.mesh.surface_get_material(0)
	for q: int in [k - 1, k]:
		if q < 0 or q >= poteaux.size() - 1: continue
		if _tombees.has(q): if is_instance_valid(_tombees[q]): _tombees[q].queue_free()
		neuf = true; _tombees[q] = _pendre(q + 1 if q == k else q, k, noir)
	if not neuf: return
	var a := []; a.resize(Mesh.ARRAY_MAX); var ii := PackedInt32Array(); var n := 0
	for t: int in [Mesh.ARRAY_VERTEX, Mesh.ARRAY_NORMAL, Mesh.ARRAY_TEX_UV]:
		var s: Variant = _a[t].slice(0, 0)
		for q in poteaux.size() - 1: if not _tombees.has(q): s.append_array(_a[t].slice(q * PAR_PORTEE, (q + 1) * PAR_PORTEE))
		a[t] = s; n = s.size()
	fil.visible = n > 0
	if n == 0: return
	var pas: int = (_a[Mesh.ARRAY_INDEX] as PackedInt32Array).size() / (poteaux.size() - 1); ii = (_a[Mesh.ARRAY_INDEX] as PackedInt32Array).slice(0, pas * (n / PAR_PORTEE)); a[Mesh.ARRAY_INDEX] = ii
	var m := ArrayMesh.new(); m.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, a); m.surface_set_material(0, noir); fil.mesh = m

## du poteau debout (d) vers le poteau tombé (v) : chute raide puis fil couché dans l'herbe
func _pendre(d: int, v: int, noir: Material) -> MeshInstance3D:
	var debout := not _tombees.has("p%d" % d); var m := MondeMaille.new(); var L: Node3D = casse.lieux
	for f in 3:
		var a := tete(d, f); var b := tete(v, f); var prec := Vector3.INF; var lat := (b - a).cross(Vector3.UP).normalized()
		for s in 15:
			var u := s / 14.0; var x := pow(u, 1.5) if debout else u; var p := a.lerp(b, x * (0.93 - f * 0.05)) + lat * sin(u * 7.0 + f * 2.1 + d) * 0.45 * u; var y: float = L.sur(Vector2(p.x, p.z), 0.02).y
			p.y = y + (6.9 * pow(maxf(0.0, 1.0 - u / 0.42), 1.6) if debout else 0.0)
			if prec != Vector3.INF: m.poutre(prec, p, 0.022, 0.022)
			prec = p
	var o := MeshInstance3D.new(); o.mesh = m.maillage(noir); o.visibility_range_end = 120.0; o.gi_mode = GeometryInstance3D.GI_MODE_DISABLED; L.add_child(o); return o
