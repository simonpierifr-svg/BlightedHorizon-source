extends SceneTree
## Fabrique les modèles remis à l'échelle 1 (mètres, face à -Z, pieds à y = 0) depuis import/Infecte_*.
## Usage : ../godot --headless --path . -s infectes/fabriquer.gd
## Produit infectes/modeles/<Nom>.res (maillage, LOD, position de repos dans CUSTOM0) et infectes/modeles/commun.res (squelette, peau, animations, vitesses des pieds).

const NOMS := ["Rodeur", "Femme", "Hazmat", "Ouvrier", "Soldat", "Ecorche"]
const FPS := 30.0
const Commun := preload("res://infectes/commun.gd")
## repère d'origine (mm, z en haut, face vers -y) -> repère du jeu (m, y en haut, face vers -z)
var M := Transform3D(Basis(Vector3(-1, 0, 0), Vector3(0, 0, 1), Vector3(0, 1, 0)), Vector3.ZERO)

## repère animé d'origine (y en bas, face vers -z) -> repère du jeu
var A := Transform3D(Basis(Vector3(-1, 0, 0), Vector3(0, -1, 0), Vector3(0, 0, 1)), Vector3.ZERO)

func _init() -> void:
	var commun: Commun = null
	for n: String in NOMS:
		var o: Node3D = (load("res://import/Infecte_%s/Infecte_%s.gltf" % [n, n]) as PackedScene).instantiate()
		var sk: Skeleton3D = o.find_children("*", "Skeleton3D", true, false)[0]
		var mi: MeshInstance3D = o.find_children("*", "MeshInstance3D", true, false)[0]
		var ap: AnimationPlayer = o.find_child("AnimationPlayer")
		if commun == null: commun = _commun(sk, mi.skin, ap)
		else: _comparer(n, commun, sk, mi.skin)
		_maillage(n, mi, sk, commun)
		o.free()
	print("enregistre commun : ", ResourceSaver.save(commun, "res://infectes/modeles/commun.res", ResourceSaver.FLAG_COMPRESS))
	quit()

func _liaison(s: Skin, nom: StringName) -> Transform3D:
	for i in s.get_bind_count():
		if s.get_bind_name(i) == nom: return s.get_bind_pose(i)
	push_error("liaison absente " + nom); return Transform3D()

## pose de l'os dans le maillage, en mètres et sans échelle
func _pose_liee(s: Skin, nom: StringName) -> Transform3D:
	var g := M * _liaison(s, nom).affine_inverse()
	return Transform3D(g.basis.orthonormalized(), g.origin * 0.001)

func _comparer(n: String, c: Commun, sk: Skeleton3D, s: Skin) -> void:
	var e := 0.0
	for i in sk.get_bone_count():
		if sk.get_bone_name(i) != c.noms[i]: push_error("os différent " + n)
		e = maxf(e, _pose_liee(s, sk.get_bone_name(i)).origin.distance_to(c.globales[i].origin))
	print(n, " écart de squelette (m) ", e)

func _commun(sk: Skeleton3D, s: Skin, ap: AnimationPlayer) -> Commun:
	var c := Commun.new()
	var n := sk.get_bone_count()
	for i in n:
		c.noms.append(sk.get_bone_name(i)); c.parents.append(sk.get_bone_parent(i))
		c.globales.append(_pose_liee(s, sk.get_bone_name(i)))
	for i in n:
		c.repos.append(c.globales[i] if c.parents[i] < 0 else c.globales[c.parents[i]].affine_inverse() * c.globales[i])
	c.peau = Skin.new()
	for i in n: c.peau.add_named_bind(c.noms[i], c.globales[i].affine_inverse())
	c.animations = AnimationLibrary.new()
	var poses := {}
	for a in ap.get_animation_list(): poses[a] = _echantillonner(ap.get_animation(a), sk, c)
	# course calée sur la marche : le pied gauche se pose au même moment
	var dm := _pose_gauche(poses["walk"], c); var dc := _pose_gauche(poses["run"], c)
	print("pose du pied gauche : marche ", dm, " course ", dc)
	poses["run"] = _decaler(poses["run"], dc - dm)
	# découpes de l'animation de chute : titubement, chute, relevé (chute à l'envers)
	var ch: Array = poses["death"]
	poses["titube"] = ch.slice(3, 64); poses["chute"] = ch.slice(56, 116)
	var rel := ch.slice(62, 114); rel.reverse(); poses["releve"] = rel
	for a: String in poses:
		var tab: Array = poses[a]
		var boucle := a in ["walk", "run", "idle"]
		var an := Animation.new(); an.length = (tab.size() - 1) / FPS; an.step = 1.0 / FPS
		an.loop_mode = Animation.LOOP_LINEAR if boucle else Animation.LOOP_NONE
		for i in n:
			var chemin := NodePath("Skeleton3D:" + c.noms[i])
			var t := an.add_track(Animation.TYPE_ROTATION_3D); an.track_set_path(t, chemin)
			var fixe := true
			for k in tab.size(): if not (tab[k][i] as Transform3D).basis.is_equal_approx((tab[0][i] as Transform3D).basis): fixe = false
			for k in (1 if fixe else tab.size()): an.rotation_track_insert_key(t, k / FPS, (tab[k][i] as Transform3D).basis.get_rotation_quaternion())
			if i <= 1:
				t = an.add_track(Animation.TYPE_POSITION_3D); an.track_set_path(t, chemin)
				for k in (tab.size() if i == 1 else 1): an.position_track_insert_key(t, k / FPS, (tab[k][i] as Transform3D).origin)
			elif c.parents[i] >= 0: pass
		c.animations.add_animation(a, an)
		if a == "chute": an.length += 8.0 # reste à terre tant qu'on ne le relève pas
		_mesures(a, tab, c)
	return c

func _echantillonner(an: Animation, sk: Skeleton3D, c: Commun) -> Array:
	var nb := int(round(an.length * FPS)); var res := []
	var pis := []
	for i in sk.get_bone_count():
		var d := {}
		for t in an.get_track_count():
			if an.track_get_path(t).get_subname(0) == c.noms[i]: d[an.track_get_type(t)] = t
		pis.append(d)
	for k in nb + 1:
		var temps := minf(k / float(nb) * an.length, an.length)
		var l: Array[Transform3D] = []
		for i in sk.get_bone_count():
			var r := sk.get_bone_rest(i)
			var q := r.basis.get_rotation_quaternion(); var p := r.origin
			if pis[i].has(Animation.TYPE_ROTATION_3D): q = an.rotation_track_interpolate(pis[i][Animation.TYPE_ROTATION_3D], temps)
			if pis[i].has(Animation.TYPE_POSITION_3D): p = an.position_track_interpolate(pis[i][Animation.TYPE_POSITION_3D], temps)
			var g := Transform3D(Basis(q), p * 0.001)
			if i == 0: g = A * g
			elif i > 1: g.origin = c.repos[i].origin # longueurs strictement constantes
			l.append(Transform3D(g.basis.orthonormalized(), g.origin))
		res.append(l)
	return res

func _global(l: Array[Transform3D], c: Commun, i: int) -> Transform3D:
	var g := l[i]; var p := c.parents[i]
	while p >= 0: g = l[p] * g; p = c.parents[p]
	return g

func _pose_gauche(tab: Array, c: Commun) -> float:
	# instant (0..1) où le pied gauche est le plus en avant
	var a := c.noms.find("LeftFoot_04"); var m := 1e9; var r := 0
	for k in tab.size() - 1:
		var z := _global(tab[k], c, a).origin.z
		if z < m: m = z; r = k
	return r / float(tab.size() - 1)

func _decaler(tab: Array, d: float) -> Array:
	var n := tab.size() - 1; var res := []
	for k in n + 1: res.append(tab[posmod(k + int(round(d * n)), n)])
	return res

func _mesures(a: String, tab: Array, c: Commun) -> void:
	var g := c.noms.find("LeftToeBase_05"); var d := c.noms.find("RightToeBase_09")
	var tg := c.noms.find("LeftFootHeel_00"); var td := c.noms.find("RightFootHeel_010")
	var mg := c.noms.find("LeftHand_037"); var md := c.noms.find("Fist.R"); var te := c.noms.find("Head")
	var bas := 1e9; var n := tab.size()
	var v := PackedFloat32Array(); var pos := []
	for k in n:
		var l: Array[Transform3D] = tab[k]
		pos.append([_global(l, c, g).origin, _global(l, c, d).origin, _global(l, c, tg).origin, _global(l, c, td).origin])
		for p: Vector3 in pos[k]: bas = minf(bas, p.y)
	if a == "run":
		var l := PackedFloat32Array(); l.resize(n - 1); l.fill(2.45); c.vitesses[a] = l; c.moyennes[a] = 2.45
	if a == "walk":
		for k in n - 1:
			# vitesse arrière du point d'appui le plus bas, pondérée entre les quatre points
			var s := 0.0; var w := 0.0
			for j in 4:
				var p0: Vector3 = pos[k][j]; var p1: Vector3 = pos[k + 1][j]
				var h := maxf(0.0, (p0.y + p1.y) * 0.5 - bas); var e := exp(-h * 60.0)
				s += (p1.z - p0.z) * FPS * e; w += e
			v.append(maxf(0.0, s / w))
		var lis := PackedFloat32Array(); var moy := 0.0; var m := v.size()
		for k in m: lis.append((v[posmod(k - 1, m)] + 2.0 * v[k] + v[(k + 1) % m]) / 4.0); moy += v[k] / m
		c.vitesses[a] = lis; c.moyennes[a] = moy
		print(a, " vitesse moyenne ", moy, " courbe ", Array(lis).map(func(x: float) -> float: return snappedf(x, 0.01)))
	print(a, " durée ", (n - 1) / FPS, " plus bas ", bas)
	if OS.get_cmdline_user_args().has("mesures") and (a == "punch" or a == "death"):
		for k in range(0, n, 4 if a == "punch" else 8):
			var l: Array[Transform3D] = tab[k]
			print("  ", snappedf(k / FPS, 0.01), " tête ", _global(l, c, te).origin.snappedf(0.01), " mainG ", _global(l, c, mg).origin.snappedf(0.01), " mainD ", _global(l, c, md).origin.snappedf(0.01), " hanche ", _global(l, c, 1).origin.snappedf(0.01), " piedG ", (pos[k][0] as Vector3).snappedf(0.01), " piedD ", (pos[k][1] as Vector3).snappedf(0.01))

func _maillage(n: String, mi: MeshInstance3D, sk: Skeleton3D, c: Commun) -> void:
	var t := mi.mesh.surface_get_arrays(0)
	var v: PackedVector3Array = t[Mesh.ARRAY_VERTEX]; var no: PackedVector3Array = t[Mesh.ARRAY_NORMAL]; var ta: PackedFloat32Array = t[Mesh.ARRAY_TANGENT]
	var cu := PackedFloat32Array(); cu.resize(v.size() * 3)
	for i in v.size():
		v[i] = M * v[i] * 0.001; no[i] = (M.basis * no[i]).normalized()
		var x := M.basis * Vector3(ta[i * 4], ta[i * 4 + 1], ta[i * 4 + 2])
		ta[i * 4] = x.x; ta[i * 4 + 1] = x.y; ta[i * 4 + 2] = x.z
		cu[i * 3] = v[i].x; cu[i * 3 + 1] = v[i].y; cu[i * 3 + 2] = v[i].z
	# indices d'os : le nouveau skin suit l'ordre du squelette
	var os: PackedInt32Array = t[Mesh.ARRAY_BONES]; var carte := PackedInt32Array()
	for i in mi.skin.get_bind_count(): carte.append(c.noms.find(mi.skin.get_bind_name(i)))
	for i in os.size(): os[i] = carte[os[i]]
	t[Mesh.ARRAY_VERTEX] = v; t[Mesh.ARRAY_NORMAL] = no; t[Mesh.ARRAY_TANGENT] = ta; t[Mesh.ARRAY_BONES] = os; t[Mesh.ARRAY_CUSTOM0] = cu
	var im := ImporterMesh.new()
	im.add_surface(Mesh.PRIMITIVE_TRIANGLES, t, [], {}, null, "corps", Mesh.ARRAY_CUSTOM_RGB_FLOAT << Mesh.ARRAY_FORMAT_CUSTOM0_SHIFT)
	im.generate_lods(25.0, 60.0, [])
	var am := im.get_mesh()
	am.custom_aabb = AABB(Vector3(-1.1, -0.4, -1.3), Vector3(2.2, 2.5, 2.6))
	print(n, " sommets ", v.size(), " lod ", im.get_surface_lod_count(0), " boîte ", mi.mesh.get_aabb().size * 0.001, " -> ", ResourceSaver.save(am, "res://infectes/modeles/%s.res" % n, ResourceSaver.FLAG_COMPRESS))
