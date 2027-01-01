extends SkeletonModifier3D
## Corrections par-dessus l'animation : regard, pieds posés, recul local des os touchés, allure propre à chacun.
const HAUT_POSE := 0.026            ## hauteur du pied (m) où l'appui commence, puis finit
const HAUT_LEVER := 0.036
const ECART_MAX := 0.16
var regard := Vector3.ZERO          ## cible dans le repère du modèle
var regard_poids := 0.0             ## voulu, 0 à 1
var pieds_actifs := false
var sol := PackedFloat32Array([0.0, 0.0])      ## hauteur du sol sous chaque pied, par rapport à la racine
var pentes: Array[Vector3] = [Vector3.UP, Vector3.UP]
var bouge := 0.0                    ## 0 immobile, 1 en course
var debout := 1.0                   ## 0 quand le corps est à terre (ni regard ni appuis)
var boite := 0.0                    ## boiterie, -1 à 1 (côté)
var mou := false                    ## corps physique actif : ne garder que les longueurs d'os
var zones: PackedInt32Array = []
var entre: PackedInt32Array = []   ## os intermédiaires sans corps, ramenés au repos quand le corps est mou
var repos: Array[Transform3D] = []

var _mou_t := 0.0
var _yaw := 0.0
var _pitch := 0.0
var _pr := 0.0
var _h := PackedFloat32Array([0.0, 0.0])
var _bassin := 0.0
var _pp := 0.0
var _ressorts := {}                 # os -> [angle: Vector3, vitesse: Vector3]
var _allure: Array = []             # [os, Quaternion]
var _jambes: Array = []
var _cou := -1
var _tete := -1
var _hanche := -1
var _temps := 0.0
var _ancre: Array[Vector3] = [Vector3.ZERO, Vector3.ZERO]   ## point d'appui tenu dans le monde
var _ancre_os := PackedInt32Array([-1, -1])
var _ecart: Array[Vector3] = [Vector3.ZERO, Vector3.ZERO]   ## correction horizontale (repère du modèle)
var _appui_os: Array = []           # [orteils, talon] de chaque pied
var _phase := 0.0
var _avant_local := Vector3.ZERO

func preparer(sk: Skeleton3D, graine: RandomNumberGenerator) -> void:
	_cou = sk.find_bone("Neck"); _tete = sk.find_bone("Head"); _hanche = sk.find_bone("Hips")
	_avant_local = (sk.get_bone_global_rest(_tete).basis.inverse() * Vector3(0, 0, -1)).normalized()
	_jambes = [[sk.find_bone("LeftUpLeg_02"), sk.find_bone("LeftLeg_03"), sk.find_bone("LeftFoot_04")], [sk.find_bone("RightUpLeg_06"), sk.find_bone("RightLeg_07"), sk.find_bone("RightFoot_08")]]
	_appui_os = [[sk.find_bone("LeftToeBase_05"), sk.find_bone("LeftFootHeel_00")], [sk.find_bone("RightToeBase_09"), sk.find_bone("RightFootHeel_010")]]
	_phase = graine.randf() * 20.0
	var pli := graine.randf_range(-0.05, 0.20); var cote := graine.randf_range(-0.10, 0.10)
	_allure = [
		[sk.find_bone("Spine1_012"), Quaternion.from_euler(Vector3(-pli * 0.5, graine.randf_range(-0.10, 0.10), cote))],
		[sk.find_bone("Torso"), Quaternion.from_euler(Vector3(-pli * 0.5, 0, cote * 0.5))],
		[_cou, Quaternion.from_euler(Vector3(pli * 0.6, 0, graine.randf_range(-0.22, 0.22)))],
		[sk.find_bone("UpperArm.L"), Quaternion.from_euler(Vector3(graine.randf_range(-0.05, 0.35), 0, graine.randf_range(-0.12, 0.05)))],
		[sk.find_bone("UpperArm.R"), Quaternion.from_euler(Vector3(graine.randf_range(-0.05, 0.35), 0, graine.randf_range(-0.05, 0.12)))]]

func secouer(os: int, axe_angle: Vector3) -> void:
	if os < 0: return
	if not _ressorts.has(os): _ressorts[os] = [Vector3.ZERO, Vector3.ZERO]
	_ressorts[os][1] = (_ressorts[os][1] + axe_angle).limit_length(16.0)

func _tourner(sk: Skeleton3D, os: int, q: Quaternion) -> void:
	var g := sk.get_bone_global_pose(os)
	sk.set_bone_global_pose(os, Transform3D(Basis(q) * g.basis, g.origin))

func _process_modification_with_delta(d: float) -> void:
	var sk := get_skeleton()
	if sk == null: return
	if mou:
		# orientations données par la physique, positions rétablies aux longueurs exactes
		_mou_t = minf(1.0, _mou_t + d * 5.0); var b: Array[Basis] = []
		for i in zones: b.append(sk.get_bone_global_pose(i).basis)
		for i in entre: sk.set_bone_pose_rotation(i, sk.get_bone_pose_rotation(i).slerp(repos[i].basis.get_rotation_quaternion(), _mou_t))
		for k in zones.size():
			var i := zones[k]
			if i != _hanche: sk.set_bone_global_pose(i, Transform3D(b[k], sk.get_bone_global_pose(sk.get_bone_parent(i)) * repos[i].origin))
		return
	d = clampf(d, 0.0, 0.1); _temps += d
	var k := debout
	if k > 0.01:
		for a: Array in _allure: _tourner(sk, a[0], Quaternion.IDENTITY.slerp(a[1], k))
		# respiration et balancement lents, propres à chacun
		var s := sin(_temps * 1.35 + _phase); var s2 := sin(_temps * 0.43 + _phase * 1.7)
		_tourner(sk, _allure[1][0], Quaternion.from_euler(Vector3(s * 0.018, s2 * 0.05 * (1.0 - bouge), s2 * 0.02) * k))
		if absf(boite) > 0.01: _tourner(sk, _allure[0][0], Quaternion(Vector3.BACK, boite * 0.10 * k))
	# recul des os touchés
	for os: int in _ressorts.keys():
		var r: Array = _ressorts[os]; var x: Vector3 = r[0]; var v: Vector3 = r[1]
		var reste := d
		while reste > 0.0:
			var h := minf(reste, 0.012); v += (-x * 130.0 - v * 13.0) * h; x += v * h; reste -= h
		r[0] = x.limit_length(0.9); r[1] = v
		var n := x.length()
		if n < 0.002 and v.length() < 0.05: _ressorts.erase(os)
		elif n > 0.0005: _tourner(sk, os, Quaternion(x / n, minf(n, 0.9)))
	# tête qui suit la cible
	_pr = move_toward(_pr, regard_poids * k, d * 1.8)
	if _pr > 0.01:
		var g := sk.get_bone_global_pose(_tete); var v := regard - g.origin
		var y := clampf(atan2(-v.x, -v.z), -1.15, 1.15); var p := clampf(atan2(v.y, Vector2(v.x, v.z).length()), -0.6, 0.6)
		var a := 1.0 - exp(-d * 7.0); _yaw = lerpf(_yaw, y, a); _pitch = lerpf(_pitch, p, a)
		# ramène la tête vers la cible en gardant une part de l'animation
		var av := (g.basis * _avant_local).normalized()
		var ya := atan2(-av.x, -av.z); var pa := asin(clampf(av.y, -1.0, 1.0))
		var dy := clampf(wrapf(_yaw - ya, -PI, PI) * _pr * 0.8, -1.2, 1.2); var dp := clampf((_pitch - pa) * _pr * 0.8, -0.8, 0.8)
		var lat := Vector3(cos(_yaw), 0, -sin(_yaw))
		_tourner(sk, _cou, Quaternion(lat, dp * 0.45) * Quaternion(Vector3.UP, dy * 0.45))
		_tourner(sk, _tete, Quaternion(lat, dp * 0.55) * Quaternion(Vector3.UP, dy * 0.55))
	_appuis(sk, d, k)

func _appuis(sk: Skeleton3D, d: float, k: float) -> void:
	_pp = move_toward(_pp, k if pieds_actifs else 0.0, d * 4.0)
	if _pp < 0.01: return
	var a := 1.0 - exp(-d * 14.0)
	for i in 2: _h[i] = lerpf(_h[i], clampf(sol[i], -0.35, 0.35), a)
	_bassin = lerpf(_bassin, minf(minf(_h[0], _h[1]), 0.0), 1.0 - exp(-d * 8.0))
	_ancrer(sk, d, k)
	if absf(_h[0]) + absf(_h[1]) + absf(_bassin) + _ecart[0].length() + _ecart[1].length() < 0.006: return
	var g := sk.get_bone_global_pose(_hanche); var cibles: Array[Transform3D] = []
	for i in 2: cibles.append(sk.get_bone_global_pose(_jambes[i][2]))
	g.origin.y += _bassin * _pp; sk.set_bone_global_pose(_hanche, g)
	for i in 2:
		var j: Array = _jambes[i]
		var gh := sk.get_bone_global_pose(j[0]); var gk := sk.get_bone_global_pose(j[1]); var ga := sk.get_bone_global_pose(j[2])
		var cible := cibles[i]; cible.origin += (Vector3.UP * _h[i] + _ecart[i]) * _pp
		var h := gh.origin; var l1 := h.distance_to(gk.origin); var l2 := gk.origin.distance_to(ga.origin)
		var v := cible.origin - h; var dist := clampf(v.length(), 0.25, (l1 + l2) * 0.995); var dir := v.normalized()
		var pli := (gk.origin - h) - dir * (gk.origin - h).dot(dir)
		pli = pli.normalized() if pli.length() > 0.01 else Vector3(0, 0, -1)
		var x := (l1 * l1 - l2 * l2 + dist * dist) / (2.0 * dist); var y := sqrt(maxf(l1 * l1 - x * x, 0.0))
		var genou := h + dir * x + pli * y; var chev := h + dir * dist
		var b1 := Basis(Quaternion((gk.origin - h).normalized(), (genou - h).normalized())) * gh.basis
		var b2 := Basis(Quaternion((ga.origin - gk.origin).normalized(), (chev - genou).normalized())) * gk.basis
		sk.set_bone_global_pose(j[0], Transform3D(b1, h)); sk.set_bone_global_pose(j[1], Transform3D(b2, genou))
		var inc := Quaternion(Vector3.UP, pentes[i]) if pentes[i].y > 0.6 else Quaternion.IDENTITY
		sk.set_bone_global_pose(j[2], Transform3D(Basis(Quaternion.IDENTITY.slerp(inc, _pp)) * cible.basis, chev))

## Dès qu'un pied touche le sol, son point d'appui (talon ou orteils) reste fixe dans le monde jusqu'au lever :
## l'animation de course fait encore avancer le pied pendant les premiers centièmes du contact.
func _ancrer(sk: Skeleton3D, d: float, k: float) -> void:
	var gt := sk.global_transform; var inv := gt.basis.inverse()
	for i in 2:
		var o: int = _appui_os[i][0]; var p := sk.get_bone_global_pose(o).origin; var q := sk.get_bone_global_pose(_appui_os[i][1]).origin
		if q.y < p.y: o = _appui_os[i][1]; p = q
		var tenu := _ancre_os[i] >= 0
		if k > 0.9 and bouge > 0.05 and p.y < (HAUT_LEVER if tenu else HAUT_POSE):
			if _ancre_os[i] != o: _ancre_os[i] = o; _ancre[i] = gt * (p + _ecart[i]) # début du contact, ou passage du talon aux orteils
			var e := inv * (_ancre[i] - gt * p); e.y = 0.0
			if e.length() > ECART_MAX: e = e.limit_length(ECART_MAX); _ancre[i] = gt * (p + e)
			_ecart[i] = e
		else:
			_ancre_os[i] = -1; _ecart[i] *= exp(-d * 11.0)
