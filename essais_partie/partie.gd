extends Node
## Robot testeur : joue « Dernier signal » dans la vraie scène main.tscn, uniquement par des évènements de manette.
## ../godot --headless --fixed-fps 30 --path . res://essais_partie/partie.tscn -- etape=tout [graine=1] [visee=0.8]
## Étapes : tout | lieux | intro | escalier | tenir | ponton | mort | eau | bord | actif | rejouer   (plusieurs : a+b)
## Toute aide (téléportation, état forcé) est imprimée avec « TRICHE ».

const P := "BH_PARTIE "
var opt := {}
var principal: Node            # Main
var monde: Node3D
var j: CharacterBody3D
var meute: Node
var mission: Node
var ok := 0; var ko := 0; var rates: Array[String] = []
var t := 0.0                   # temps de jeu écoulé depuis le lancement du robot

# conduite
var chemin := PackedVector3Array()
var ic := 0
var tire := false
var combat := true
var regard_force: Variant = null
var coince_t := 0.0; var coince_p := Vector3.ZERO
var coincements: Array = []
var manoeuvre := 0.0; var manoeuvre_dir := Vector2.ZERO
var course_dem := 0.0
var _ennemi: Node3D; var _vu_t := 0.0; var _err := Vector2.ZERO; var _err_t := 0.0
var imprecision := 0.8
# mesures
var dist := 0.0; var _pp := Vector3.ZERO
var degats := 0.0; var _s_prec := 100.0; var morts := 0
var tirs := 0; var _mun_prec: Array = [0, 0, 0, 0]; var _obj_prec := 0
var sous_terrain := 0; var chute_v := 0.0
var suivis := {}               # id -> Dictionary
var _st := 0.0
var plans := {}                # cellules bloquées connues

func _ready() -> void:
	for a: String in OS.get_cmdline_user_args():
		var q := a.trim_prefix("--").split("=", true, 1); opt[q[0]] = q[1] if q.size() > 1 else ""
	seed(int(opt.get("graine", "1"))); imprecision = float(opt.get("visee", "0.8"))
	process_mode = Node.PROCESS_MODE_ALWAYS
	_vie.call_deferred()

func dire(s: String) -> void: print(P, "[%6.1f s] " % t, s)
func verif(nom: String, c: bool, d: Variant = "") -> bool:
	if c: ok += 1
	else: ko += 1; rates.append(nom)
	dire(("OK    " if c else "ÉCHEC ") + nom + "  " + str(d)); return c

func _vie() -> void:
	# le robot survit au changement de scène : main.tscn est la vraie scène courante, donc « Rejouer » marche comme en vrai
	var arbre := get_tree(); arbre.current_scene = null; reparent(arbre.root)
	var murs := Time.get_ticks_msec()
	get_tree().change_scene_to_file("res://main.tscn")
	await charger(not str(opt.get("etape", "tout")).contains("intro"))
	dire("chargement réel %d ms, départ joueur %s" % [Time.get_ticks_msec() - murs, r(j.global_position)])
	for e: String in str(opt.get("etape", "tout")).split("+"):
		dire("===== " + e); relacher(); await call("e_" + e)
	relacher()
	dire("BILAN %d OK / %d ; échecs : %s" % [ok, ok + ko, rates]); bilan_coince()
	dire("temps de jeu %.0f s, temps réel %d s" % [t, (Time.get_ticks_msec() - murs) / 1000])
	var tous: Array = load("res://jeu/outils/repliques.gd").call("liste"); var muets: Array = tous.filter(func(x: Dictionary) -> bool: return not Voix.dites.has(x["texte"])).map(func(x: Dictionary) -> String: return x["qui"] + ":" + str(x["texte"]).left(34).replace("\n", " "))
	dire("VOIX dites en jeu %d / %d ; pas entendues : %s" % [tous.size() - muets.size(), tous.size(), muets])
	get_tree().quit()

## attend que main.tscn ait posé monde, joueur, meute (et mission si passer)
func charger(passer: bool) -> void:
	principal = null; mission = null; suivis.clear()
	for i in 3000:
		await get_tree().process_frame
		principal = get_tree().current_scene
		if principal and is_instance_valid(principal.get("joueur")) and principal.joueur.is_inside_tree(): break
	monde = principal.monde; j = principal.joueur; _pp = j.global_position; coince_p = _pp
	j.connect("mort", func() -> void: morts += 1; dire("!! MORT du joueur en %s, étape %s" % [r(j.global_position), mission.etape if mission else "-"]))
	j.connect("reapparu", func() -> void: _pp = j.global_position; dire("réapparu en %s" % r(j.global_position)))
	_s_prec = j.sante; _mun_prec = j.munitions.duplicate(); _obj_prec = j.objet
	if passer: await attendre_mission(true)

func attendre_mission(passer: bool) -> void:
	var n = 0
	while not principal.has_node("Mission") and n < 1200:
		n += 1
		if passer and n % 15 == 10: btn(JOY_BUTTON_A, true)
		elif passer and n % 15 == 12: btn(JOY_BUTTON_A, false)
		await image()
	btn(JOY_BUTTON_A, false); await image(); await image()
	mission = principal.get_node_or_null("Mission"); meute = principal.meute; corriger_nav()
	verif("la mission démarre", mission != null and j.actif, "après %d images" % n)
	if passer:
		var vy: float = -9.0; for i in 12: await image(); vy = maxf(vy, j.velocity.y)
		verif("passer l'intro avec croix ne fait pas sauter le joueur", vy < 1.0, "vitesse verticale max %.1f m/s" % vy)

# ------------------------------------------------------------------ entrées
var _axes = {}
func axe(a: JoyAxis, v: float) -> void:
	if absf(float(_axes.get(a, 9.0)) - v) < 0.0005: return
	_axes[a] = v; var e = InputEventJoypadMotion.new(); e.axis = a; e.axis_value = v; Input.parse_input_event(e)
func btn(b: JoyButton, v: bool) -> void:
	var e = InputEventJoypadButton.new(); e.button_index = b; e.pressed = v; e.pressure = float(v); Input.parse_input_event(e)
func taper(b: JoyButton) -> void:
	btn(b, true); await image(); await image(); btn(b, false); await image()
func relacher() -> void:
	for a: JoyAxis in [JOY_AXIS_LEFT_X, JOY_AXIS_LEFT_Y, JOY_AXIS_RIGHT_X, JOY_AXIS_RIGHT_Y, JOY_AXIS_TRIGGER_LEFT, JOY_AXIS_TRIGGER_RIGHT]: axe(a, 0.0)
	chemin = PackedVector3Array(); tire = false

## une image de jeu, avec toutes les mesures
func image() -> void:
	await get_tree().process_frame
	var dt = get_process_delta_time(); t += dt
	if not is_instance_valid(j): return
	var p = j.global_position; var d = Vector2(p.x - _pp.x, p.z - _pp.z).length()
	if d < 1.0: dist += d
	_pp = p
	if j.sante < _s_prec: degats += _s_prec - j.sante
	_s_prec = j.sante
	if j.objet == _obj_prec and j.objet < 3 and j.munitions[j.objet] < _mun_prec[j.objet]: tirs += _mun_prec[j.objet] - j.munitions[j.objet]
	_mun_prec = j.munitions.duplicate(); _obj_prec = j.objet; chute_v = minf(chute_v, j.velocity.y)
	if j.velocity.y < -12.0 and fmod(t, 1.0) < 0.034: dire("!! CHUTE vy %.1f en %s, au sol %s, étape %s" % [j.velocity.y, r(p), j.is_on_floor(), mission.id() if is_instance_valid(mission) else "-"])
	if p.y < monde.hauteur(p.x, p.z) - 0.7:
		sous_terrain += 1
		if sous_terrain % 30 == 1: dire("!! SOUS LE TERRAIN %s, sol %.2f" % [r(p), monde.hauteur(p.x, p.z)])
	_st -= dt
	if _st <= 0.0: _st = 0.25; suivre_infectes(0.25)
	if not _dans_film and is_instance_valid(mission) and occupe(): await passer_film()

## film ou feuille à l'écran : comme un joueur pressé, on tient croix, et on referme la feuille avec triangle
var _dans_film := false; var films := 0; var feuilles := 0
func occupe() -> bool: return mission._change or is_instance_valid(mission.film) or is_instance_valid(mission.lecture)
func passer_film() -> void:
	_dans_film = true; var ax = _axes.duplicate(); for a: JoyAxis in ax: axe(a, 0.0)
	var f: bool = is_instance_valid(mission.film); var l: bool = is_instance_valid(mission.lecture); var t0 = t; var sa: float = j.sante
	while occupe() and t - t0 < 90.0:
		if is_instance_valid(mission.film): f = true; btn(JOY_BUTTON_A, t - t0 > 1.0)
		elif is_instance_valid(mission.lecture): l = true; btn(JOY_BUTTON_A, false); await attendre(1.0); await taper(JOY_BUTTON_Y)
		else: btn(JOY_BUTTON_A, false)
		await image()
	btn(JOY_BUTTON_A, false); await image(); await image()
	if f: films += 1
	if l: feuilles += 1
	if f or l: dire("%s passé en %.1f s, vie %.0f -> %.0f, étape %s" % ["film" if f else "feuille", t - t0, sa, j.sante, mission.id()])
	_pp = j.global_position; coince_p = _pp; coince_t = 0.0; _dans_film = false

func attendre(s: float) -> void:
	var f = t + s
	while t < f: await image()

func suivre_infectes(dt: float) -> void:
	var camp: Vector3 = monde.lieu("camp").origin
	for s: Dictionary in suivis.values(): if not s.mort and is_instance_valid(s.n) and s.n.etat == 7: s.mort = true; s.etat = "mort"
	for i: Node3D in get_tree().get_nodes_in_group("infectes"):
		if not "etat" in i: continue
		var id = i.get_instance_id(); var p = i.global_position
		if not suivis.has(id): suivis[id] = {"n": i, "vague": i.has_meta("vague"), "ne": p, "ne_t": t, "mod": i.modele, "djm": 1e9, "dcm": 1e9, "pt": p, "tt": t, "bloque": 0.0, "bloque_max": 0.0, "ou": p, "mort": false, "arrive": -1.0, "sous": 0, "ymax": -1e9, "saute": 0}
		var s: Dictionary = suivis[id]; s.vague = s.vague or i.has_meta("vague"); s.fin = p; s.etat = i.nom_etat()
		if i.etat == 7: s.mort = true; continue
		s.djm = minf(s.djm, p.distance_to(j.global_position)); s.dcm = minf(s.dcm, p.distance_to(camp)); s.ymax = maxf(s.ymax, p.y)
		if s.arrive < 0.0 and p.distance_to(j.global_position) < 12.0: s.arrive = t - s.ne_t
		if p.y < monde.hauteur(p.x, p.z) - 0.8: s.sous += 1
		if s.has("av") and p.distance_to(s.av) > 3.0: s.saute += 1
		s.av = p
		# bloqué : veut avancer (cherche ou poursuit, vitesse voulue) mais bouge de moins de 0,4 m en 2 s
		if t - s.tt >= 2.0:
			if p.distance_to(s.pt) < 0.4 and i.etat in [2, 3] and i._v_voulue > 0.1 and p.distance_to(j.global_position) > 2.5: s.bloque += 2.0
			else: s.bloque = 0.0
			if s.bloque > s.bloque_max: s.bloque_max = s.bloque; s.ou = p
			s.pt = p; s.tt = t

func bilan_infectes(titre: String, vague_seule: bool) -> void:
	var n = 0; var loin = 0; var tu = 0; var arr = 0; var blo = 0; var jam = 0; var details: Array = []
	for id: int in suivis:
		var s: Dictionary = suivis[id]
		if vague_seule and not s.vague: continue
		n += 1
		if s.mort: tu += 1
		if s.arrive >= 0.0: arr += 1
		elif s.mort: loin += 1
		else: jam += 1
		if s.bloque_max >= 6.0: blo += 1
		if (s.arrive < 0.0 and vague_seule and not s.mort) or s.bloque_max >= 6.0 or s.sous > 0: details.append("   %s né %s, fin %s, état %s, au plus près du joueur %.0f m, bloqué max %.0f s en %s, vie %.0f s, sous terrain %d, sauts %d" % [s.mod, r(s.ne), r(s.fin), s.etat, s.djm, s.bloque_max, r(s.ou), t - s.ne_t, s.sous, s.saute])
	dire("%s : %d apparus, %d tués, %d arrivés à moins de 12 m du joueur, %d tués avant d'arriver, %d encore en vie et jamais arrivés, %d bloqués 6 s ou plus" % [titre, n, tu, arr, loin, jam, blo])
	for d: String in details: print(P, d)

var _m = {}
func debut(nom: String) -> void: _m = {"nom": nom, "t": t, "d": dist, "deg": degats, "tirs": tirs, "morts": morts, "tues": meute.tues, "c": coincements.size(), "st": sous_terrain}; chute_v = 0.0; dire("--- " + nom)
func fin(c: bool, plus := "") -> bool:
	verif(_m.nom, c, "durée %.1f s, distance %.0f m, dégâts %.0f, tirs %d, tués %d, morts %d, coincé %d fois, images sous terrain %d, chute max %.1f m/s, vie %.0f, munitions %s réserves %s %s" % [t - _m.t, dist - _m.d, degats - _m.deg, tirs - _m.tirs, meute.tues - _m.tues, morts - _m.morts, coincements.size() - _m.c, sous_terrain - _m.st, chute_v, j.sante, j.munitions.slice(0, 3), j.reserves.slice(0, 3), plus]); return c

func bilan_coince() -> void:
	var g := {}; for c: Array in coincements: g.get_or_add("%s %s" % [c[0], c[3]], []).append(c[1])
	dire("coincements : %d en %d endroits" % [coincements.size(), g.size()]); for k: String in g: print(P, "   %d fois %s" % [g[k].size(), k.left(330)])

# ------------------------------------------------------------------ itinéraires
func espace() -> PhysicsDirectSpaceState3D: return monde.get_world_3d().direct_space_state
var _cyl: CylinderShape3D
func libre_en(p: Vector3, ray := 0.42) -> bool:
	if _cyl == null: _cyl = CylinderShape3D.new(); _cyl.height = 1.32
	_cyl.radius = ray; var q = PhysicsShapeQueryParameters3D.new(); q.shape = _cyl; q.collision_mask = 1; q.exclude = [j.get_rid()]; q.transform.origin = p + Vector3.UP * 1.06
	return espace().intersect_shape(q, 1).is_empty()
func sol_en(x: float, z: float) -> float:
	var h = maxf(monde.hauteur(x, z), -1.0); var c: Dictionary = espace().intersect_ray(PhysicsRayQueryParameters3D.create(Vector3(x, h + 2.2, z), Vector3(x, h - 2.0, z), 1))
	return c.position.y if c else h

## A* maison, maille 1 m, sur toute l'île (l'intérieur de la maison passe par la carte des infectés).
func astar(de: Vector3, a: Vector3) -> PackedVector3Array:
	var s = Vector2i(roundi(de.x), roundi(de.z)); var b = Vector2i(roundi(a.x), roundi(a.z)); var g = {s: 0.0}; var av = {}; var ys = {s: sol_en(s.x, s.y)}; var tas: Array = [[0.0, s]]; var clos = {}; var vus = 0
	while not tas.is_empty():
		var c: Vector2i = pop(tas)
		if clos.has(c): continue
		clos[c] = true; vus += 1
		if c == b or (Vector2(c - b).length() < 1.6 and absf(float(ys[c]) - a.y) < 1.0): b = c; break
		if vus > 40000: return PackedVector3Array()
		for dx in [-1, 0, 1]: for dz in [-1, 0, 1]:
			if dx == 0 and dz == 0: continue
			var n: Vector2i = c + Vector2i(dx, dz)
			if clos.has(n): continue
			if not ys.has(n): ys[n] = sol_en(n.x, n.y) if absi(n.x) < 195 and absi(n.y) < 195 else -99.0
			var y: float = ys[n]; var lg = Vector2(dx, dz).length(); var dy = y - float(ys[c])
			if y < -0.5 or absf(dy) / lg > 0.8 or (absf(dy) > 0.36 and (absf(y - monde.hauteur(n.x, n.y)) > 0.12 or absf(float(ys[c]) - monde.hauteur(c.x, c.y)) > 0.12)): continue
			if not plans.has(n): plans[n] = libre_en(Vector3(n.x, y, n.y), 0.5)
			if not plans[n]: continue
			var mi = Vector4i(c.x, c.y, n.x, n.y)
			if not plans.has(mi): plans[mi] = libre_en(Vector3((c.x + n.x) * 0.5, maxf(y, float(ys[c])), (c.y + n.y) * 0.5), 0.42)
			if not plans[mi]: continue
			if dx != 0 and dz != 0 and (plans.get(c + Vector2i(dx, 0), true) == false or plans.get(c + Vector2i(0, dz), true) == false): continue
			var co: float = float(g[c]) + lg * (1.0 + absf(dy) * 1.5)
			if co < float(g.get(n, 1e18)): g[n] = co; av[n] = c; pousser(tas, [co + Vector2(n - b).length(), n])
	if not clos.has(b): return PackedVector3Array()
	var l = PackedVector3Array(); var k = b
	while av.has(k): l.append(Vector3(k.x, ys[k], k.y)); k = av[k]
	l.reverse(); return l
func pousser(h: Array, e: Array) -> void:
	h.append(e); var i = h.size() - 1
	while i > 0:
		var p = (i - 1) >> 1
		if h[p][0] <= h[i][0]: break
		var x: Array = h[p]; h[p] = h[i]; h[i] = x; i = p
func pop(h: Array) -> Vector2i:
	var r0: Vector2i = h[0][1]; var der: Array = h.pop_back()
	if h.is_empty(): return r0
	h[0] = der; var i = 0
	while true:
		var m = i; for k in [2 * i + 1, 2 * i + 2]: if k < h.size() and h[k][0] < h[m][0]: m = k
		if m == i: break
		var x: Array = h[m]; h[m] = h[i]; h[i] = x; i = m
	return r0

## chemin de la carte des infectés ; vide s'il n'atteint pas le but
func par_carte(a: Vector3, tol := 1.2) -> PackedVector3Array:
	var c = NavigationServer3D.map_get_path(monde.get_world_3d().navigation_map, j.global_position, a, true, 1)
	if c.size() < 2 or c[c.size() - 1].distance_to(a) > tol: return PackedVector3Array()
	return c

## vrai si la partie est finie, ou si l'étape attendue vient de changer
var attendue := -1
func finie() -> bool: return is_instance_valid(mission) and (mission.finie() or (attendue >= 0 and mission.etape != attendue))

func longueur(c: PackedVector3Array) -> float:
	var l = 0.0; for i in c.size() - 1: l += c[i].distance_to(c[i + 1])
	return l

# ------------------------------------------------------------------ conduite
func regarder(p: Vector3, gain := 7.0) -> float:
	var o: Vector3 = j.camera.global_position; var v = p - o; var ex = wrapf(atan2(-v.x, -v.z) - j._lacet, -PI, PI) + _err.x; var ey: float = atan2(v.y, Vector2(v.x, v.z).length()) - j._tangage + _err.y
	var zoom = lerpf(1.0, 0.52, j.visee); var w = Vector2(-ex * gain / (3.3 * zoom), -ey * gain / (2.2 * zoom)); var c = minf(1.0, w.length())
	if c < 0.002: axe(JOY_AXIS_RIGHT_X, 0.0); axe(JOY_AXIS_RIGHT_Y, 0.0)
	else: var s = w.normalized() * (0.11 + 0.85 * pow(c, 1.0 / 1.9)); axe(JOY_AXIS_RIGHT_X, clampf(s.x, -1, 1)); axe(JOY_AXIS_RIGHT_Y, clampf(s.y, -1, 1))
	return Vector2(ex, ey).length()

func pousser_stick(dir: Vector3, force := 1.0) -> void:
	var l = Basis(Vector3.UP, j._lacet).inverse() * dir; var v = Vector2(l.x, l.z); v = v.normalized() * force if v.length() > 0.01 else Vector2.ZERO
	axe(JOY_AXIS_LEFT_X, v.x); axe(JOY_AXIS_LEFT_Y, v.y)

func vue_libre(a: Vector3, b: Vector3) -> bool: return espace().intersect_ray(PhysicsRayQueryParameters3D.create(a, b, 1 | 16, [j.get_rid()])).is_empty()

func point_vise(i: Node3D) -> Vector3:
	var z: Variant = i.zones.get("Torso"); return (z.get_child(0) as Node3D).global_position if z else i.global_position + Vector3.UP * 1.2

func chercher_ennemi(portee: float) -> Node3D:
	var m = portee; var r0: Node3D = null; var o: Vector3 = j.camera.global_position
	for i: Node3D in get_tree().get_nodes_in_group("infectes"):
		if not "etat" in i or i.etat == 7: continue
		var d = i.global_position.distance_to(j.global_position)
		if d < m and vue_libre(o, point_vise(i)): m = d; r0 = i
	return r0

## Vise et tire ; vrai si un combat occupe le robot. Réaction 0,35 s, visée imprécise de quelques dixièmes de degré à 1°.
func combattre(portee: float) -> bool:
	if opt.get("combat", "") == "non": return false
	var dt = get_process_delta_time(); var e = chercher_ennemi(portee)
	if e != _ennemi: _ennemi = e; _vu_t = 0.0
	if e == null: axe(JOY_AXIS_TRIGGER_LEFT, 0.0); axe(JOY_AXIS_TRIGGER_RIGHT, 0.0); _err = Vector2.ZERO; return false
	_vu_t += dt; _err_t -= dt
	if _err_t <= 0.0: _err_t = randf_range(0.25, 0.6); _err = Vector2(randfn(0.0, 1.0), randfn(0.0, 1.0)) * deg_to_rad(imprecision)
	var d = e.global_position.distance_to(j.global_position); var ec = regarder(point_vise(e), 9.0)
	axe(JOY_AXIS_TRIGGER_LEFT, 1.0 if d > 4.0 else 0.0)
	var marge = atan(0.28 / maxf(d, 0.5)) + 0.01; var f: bool = _vu_t > 0.35 and ec < marge + _err.length()
	if j.objet != 0: f = f and fmod(t, 0.3) < 0.15      # armes au coup par coup : relâcher entre deux
	if j.munitions[j.objet] == 0 and j.reserves[j.objet] == 0 and fmod(t, 1.0) < 0.034: dire("arme %d vide, change" % j.objet); btn(JOY_BUTTON_RIGHT_SHOULDER, true); get_tree().create_timer(0.1).timeout.connect(func() -> void: btn(JOY_BUTTON_RIGHT_SHOULDER, false))
	axe(JOY_AXIS_TRIGGER_RIGHT, 1.0 if f else 0.0)
	# recule s'il est trop près et que la place est libre
	var dos = (j.global_position - e.global_position); dos.y = 0.0; dos = dos.normalized()
	if d < 4.5:
		for a: float in [0.0, 0.6, -0.6, 1.2, -1.2]:
			var v = dos.rotated(Vector3.UP, a); var q = j.global_position + v * 1.3
			if libre_en(Vector3(q.x, j.global_position.y + 0.1, q.z), 0.36) and monde.hauteur(q.x, q.z) > -0.4: pousser_stick(v); return true
	pousser_stick(Vector3.ZERO); return true

func recharger_si_calme() -> void:
	if _ennemi == null and j.objet != 0 and j.munitions[0] + j.reserves[0] > 0 and not j.vue.occupee(): await taper(JOY_BUTTON_LEFT_SHOULDER)
	if j.munitions[j.objet] < 18 and j.objet == 0 and j.reserves[0] > 0 and not j.vue.occupee() and _ennemi == null: await taper(JOY_BUTTON_X)

func noter_coince() -> void:
	var qui: Array = []
	for i in j.get_slide_collision_count(): var c: Object = j.get_slide_collision(i).get_collider(); if c is Node and str(c.name) != "Sol": qui.append("%s n=%s" % [nom_de(c), r(j.get_slide_collision(i).get_normal())])
	var b = Vector3(j.global_position); var q = PhysicsShapeQueryParameters3D.new(); var s = SphereShape3D.new(); s.radius = 0.8; q.shape = s; q.collision_mask = 21; q.exclude = [j.get_rid()]; q.transform.origin = b + Vector3.UP * 0.8
	for h in espace().intersect_shape(q, 6): if str(h.collider.name) != "Sol": qui.append("près : " + nom_de(h.collider))
	coincements.append([r(b), "t=%.0f" % t, _m.get("nom", ""), qui]); if coincements.size() < 25: dire("coincé en %s : %s" % [r(b), str(qui).left(260)])
func nom_de(n: Node) -> String:
	var s = str(n.name)
	for c in n.get_children(): if not c is CollisionShape3D: s += "/" + (str(c.scene_file_path).get_file() if c.scene_file_path != "" else str(c.name)); break
	return str(n.get_parent().name) + ">" + s

## Suit un chemin déjà calculé. Combat en route s'il le faut.
func suivre(c: PackedVector3Array, arrivee: float, limite: float, courir := true) -> bool:
	chemin = c; ic = 0; var t0 = t; coince_p = j.global_position; coince_t = 0.0; var essais = 0; var but = c[c.size() - 1]; var morts0 = morts
	while t - t0 < limite:
		await image(); var dt = get_process_delta_time()
		if morts > morts0: relacher(); return false
		if finie(): relacher(); return true
		if not j.vivant: continue
		if combat and combattre(15.0): coince_t = 0.0; coince_p = j.global_position; continue
		await recharger_si_calme()
		var p = j.global_position
		while ic < c.size() - 1 and Vector2(c[ic].x - p.x, c[ic].z - p.z).length() < 0.55: ic += 1
		if ic >= c.size() - 1 and Vector2(but.x - p.x, but.z - p.z).length() < arrivee and absf(but.y - p.y) < 0.9: relacher(); return true
		var w = c[ic]; var d = w - p; d.y = 0.0
		var loin = ic; var l = 0.0
		while loin < c.size() - 1 and l < 3.0: l += c[loin].distance_to(c[loin + 1]); loin += 1
		if Vector2(c[loin].x - p.x, c[loin].z - p.z).length() > 0.5: regarder(c[loin] + Vector3.UP * 1.45, 4.0)
		if manoeuvre > 0.0: manoeuvre -= dt; pousser_stick(d.normalized().rotated(Vector3.UP, manoeuvre_dir.x))
		else: pousser_stick(d)
		# course : clic du stick gauche, comme un joueur
		course_dem -= dt
		if courir and not j.en_course and j.endurance > 45.0 and course_dem <= 0.0 and c.size() - ic > 5: course_dem = 1.0; btn(JOY_BUTTON_LEFT_STICK, true)
		elif course_dem > 0.0 and course_dem < 0.9: btn(JOY_BUTTON_LEFT_STICK, false)
		if p.distance_to(coince_p) > 0.35: coince_p = p; coince_t = 0.0
		else: coince_t += dt
		if coince_t > 1.2:
			coince_t = 0.0; essais += 1; noter_coince()
			if essais > 10: relacher(); return false
			manoeuvre = 0.7; manoeuvre_dir = Vector2([1.2, -1.2, 2.2, -2.2][essais % 4], 0)
			if essais % 2 == 1: await taper(JOY_BUTTON_A)
	relacher(); return false

## Rejoint un point du dehors, avec nouvelle route après chaque échec. Une mort renvoie au départ : on repart de là.
func rejoindre(but: Vector3, arrivee: float, limite: float) -> bool:
	var t0 = t; var tour = 0
	while t - t0 < limite and tour < 6 + 3 * (morts - int(_m.get("morts", 0))):
		tour += 1
		if finie(): return true
		while not j.vivant: await image()
		await attendre(0.1); var ms = Time.get_ticks_msec(); var c = astar(j.global_position, but)
		if c.is_empty(): dire("aucune route de %s à %s" % [r(j.global_position), r(but)]); return false
		dire("route de %.0f m vers %s (calcul %d ms)" % [longueur(c), r(but), Time.get_ticks_msec() - ms])
		if await suivre(c, arrivee, limite - (t - t0)): return true
	return false

## Se place à portée, regarde l'objet et appuie sur triangle.
func utiliser(o: Node3D, nom: String) -> bool:
	var t0 = t; var haut = 0.12
	while t - t0 < 25.0:
		await image()
		if not is_instance_valid(o): return true
		if combat and combattre(12.0): continue
		var v = o.global_position + Vector3.UP * haut; regarder(v, 6.0)
		var d = v - j.global_position; d.y = 0.0; pousser_stick(d, 0.55 if d.length() > 1.1 else 0.0)
		if t - t0 > 6.0: haut = 0.05 + 0.25 * absf(sin(t))    # balaie un peu
		if j._cible_action == o:
			pousser_stick(Vector3.ZERO); var tx: String = o.texte_action(); await taper(JOY_BUTTON_Y); await image()
			dire("triangle sur « %s » à %.2f m, après %.1f s" % [tx, d.length(), t - t0]); return true
	var h: Dictionary = espace().intersect_ray(PhysicsRayQueryParameters3D.create(j.camera.global_position, o.global_position + Vector3.UP * 0.1, 17, [j.get_rid()]))
	dire("objet « %s » jamais ciblé ; joueur %s, objet %s, rayon : %s" % [nom, r(j.global_position), r(o.global_position), nom_de(h.collider) if h else "rien"]); return false

func objet(texte: String, pres: Vector3 = Vector3.INF) -> Node3D:
	var m: Node3D = null; var dm = 1e9
	for c in mission.get_children():
		if c is StaticBody3D and c.has_method("texte_action") and str(c.texte_action()).begins_with(texte):
			var d: float = 0.0 if pres == Vector3.INF else (c as Node3D).global_position.distance_to(pres)
			if d < dm: dm = d; m = c
	return m

## Point libre au sol à côté d'un objet, d'où l'œil le voit.
func poste(o: Vector3) -> Vector3:
	for ra: float in [1.2, 1.5, 0.9, 1.8]: for k in 12:
		var q = o + Vector3(cos(k * TAU / 12), 0, sin(k * TAU / 12)) * ra; q.y = sol_en(q.x, q.z)
		if absf(q.y - o.y) < 1.3 and libre_en(q, 0.45) and espace().intersect_ray(PhysicsRayQueryParameters3D.create(q + Vector3.UP * 1.66, o + Vector3.UP * 0.25, 1, [j.get_rid(), mission.radio.get_rid()])).is_empty(): return q
	dire("aucun poste libre autour de %s" % r(o)); return o

func r(v: Vector3) -> String: return "(%.1f, %.2f, %.1f)" % [v.x, v.y, v.z]
func tricher(p: Vector3, vers: Vector3, quoi: String) -> void:
	dire("TRICHE : téléportation en %s, %s" % [r(p), quoi]); var d = vers - p; d.y = 0.0
	j.teleporter(Transform3D(Basis.looking_at(d.normalized() if d.length() > 0.1 else Vector3.FORWARD), p)); _pp = j.global_position; await attendre(0.3)

# ------------------------------------------------------------------ la partie
func dans_maison() -> bool: var m: Vector3 = (monde.lieux.get_node("Maison") as Node3D).global_transform.affine_inverse() * j.global_position; return absf(m.x) < 5.2 and absf(m.z) < 4.6 and m.y > -0.2

func e_tout() -> void:
	var t0 = t
	while not mission.finie() and t - t0 < 2600.0:
		if not await une_etape(): break
	attendue = -1
	dire("PARTIE : étape finale %s, durée mission %.0f s, robot %.0f s, distance %.0f m, tirs %d, dégâts %.0f, morts %d, films %d, feuilles %d" % [mission.id(), mission.duree, t - t0, dist, tirs, degats, morts, films, feuilles]); bilan_infectes("toute la partie", false)
	verif("toute l'histoire jouée jusqu'à la fin", mission.finie(), mission.id())
	if mission.finie(): await e_fin_suite(); await e_rejouer_suite()

## Joue l'étape en cours comme un joueur : suit l'objectif affiché. Une mort fait recommencer l'étape.
func une_etape() -> bool:
	var s: Dictionary = mission.e(); var e: int = mission.etape; var n: String = s.id; attendue = e; debut("%d. %s : %s" % [e, n, s.objectif]); var deb = t; var a = true
	if s.type == "tenir":
		var m0 = morts; await tenir(); attendue = -1; return fin(mission.etape == e + 1 or morts > m0, "étape %s" % mission.id())
	if s.type == "combat":
		while mission.etape == e and t - deb < 130.0: await image(); if j.vivant and not combattre(30.0): pousser_stick(Vector3.ZERO); axe(JOY_AXIS_RIGHT_X, 0.45); axe(JOY_AXIS_RIGHT_Y, 0.0); await recharger_si_calme()
		relacher(); attendue = -1; return fin(mission.etape == e + 1)
	if dans_maison() and not n in ["mot", "recepteur", "depart"]: await sortir()
	for essai in 4:
		if mission.etape != e: break
		while not j.vivant: await image()
		if s.type == "aller": a = await rejoindre(mission._but(), minf(2.5, float(s.r) * 0.35), 420.0); await attendre(1.0); continue
		var o: Node3D = mission.radio if s.type == "radio" else mission._quete.get(n)
		if o == null: dire("objet de l'étape absent"); break
		if n == "mot":
			if not dans_maison(): a = await rejoindre(local(Vector3(-0.2, 0.0, 6.2)), 1.0, 120.0); a = await suivre(PackedVector3Array([local(Vector3(-0.2, 0.0, 6.2)), local(Vector3(-0.2, 0.24, 2.0))]), 0.8, 20.0, false) and a
			var c = par_carte(o.global_position, 2.0); if not c.is_empty(): await suivre(c, 1.3, 20.0, false)
			a = await utiliser(o, n)
		elif n == "recepteur": a = await etage(o)
		elif o.global_position.distance_to(j.global_position) < 2.8: a = await utiliser(o, n)
		else: a = await rejoindre(poste(o.global_position), 0.8, 300.0) and await utiliser(o, n)
		await attendre(1.0)
	if n == "preparer": soins()
	attendue = -1; return fin(mission.etape == e + 1, "étape %s" % mission.id())

func soins() -> void: dire("avant l'appel : vie %.0f, munitions %s, réserves %s" % [j.sante, j.munitions, j.reserves])

func local(v: Vector3) -> Vector3: return (monde.lieux.get_node("Maison") as Node3D).global_transform * v

func etage(o: Node3D) -> bool:
	var but = o.global_position; await attendre(1.0)
	var c = par_carte(but); var a = false
	verif("carte des infectés : chemin rez-de-chaussée -> étage", not c.is_empty(), "%d points, %.1f m" % [c.size(), longueur(c)])
	if not c.is_empty(): a = await suivre(c, 1.3, 60.0, false)
	if not a:
		dire("escalier suivi avec des points à la main"); var s = PackedVector3Array(); for v in [Vector3(-0.2, 0.24, 0.5), Vector3(-0.2, 0.24, -1.6), Vector3(3.9, 0.24, -1.9), Vector3(3.9, 0.24, -3.0), Vector3(-1.4, 3.14, -3.0), Vector3(-2.4, 3.14, -0.6)]: s.append(local(v))
		a = await suivre(s, 1.0, 60.0, false)
	var h = j.global_position.y - monde.lieu("maison").origin.y; dire("hauteur gagnée %.2f m" % h); a = a and h > 2.4 and await utiliser(o, "récepteur"); return a

func sortir() -> void:
	for but: Vector3 in [monde.lieu("maison").origin, local(Vector3(-0.2, 0.24, 6.0))]:
		var c = par_carte(but)
		if c.is_empty(): dire("pas de chemin de carte de %s vers %s" % [r(j.global_position), r(but)]); c = PackedVector3Array([local(Vector3(-1.6, 3.14, -3.0)), local(Vector3(3.9, 0.24, -3.0)), local(Vector3(3.9, 0.24, -1.9)), local(Vector3(-0.2, 0.24, -1.5)), but]) if j.global_position.y > but.y + 1.5 else PackedVector3Array([but])
		if not await suivre(c, 1.0, 40.0, false): dire("sortie de la maison ratée vers %s, joueur %s" % [r(but), r(j.global_position)])

func aller_a(n: String) -> void:
	dire("TRICHE : étape forcée à " + n); mission._aller(Recit.rang(n)); await image(); await tricher(poste(mission.radio.global_position), mission.radio.global_position, "devant la radio")
func e_tenir() -> void: await aller_a("preparer"); for k in 3: if not await une_etape(): break

func tenir() -> void:
	var camp: Vector3 = monde.lieu("camp").origin; var dep = t; var sec = 0.0; var mins: float = j.sante; var m0 = morts
	while mission.id() == "tenir" and t - dep < 160.0 and morts == m0:
		await image(); mins = minf(mins, j.sante)
		if t - dep > sec + 15.0: sec += 15.0; dire("  appel %.0f s : vie %.0f, munitions %d+%d, vivants %d, tués %d" % [t - dep, j.sante, j.munitions[0], j.reserves[0], meute.vivants.size(), meute.tues])
		if not j.vivant: continue
		if j.global_position.distance_to(camp) > 40.0 and _ennemi == null: await rejoindre(poste(mission.radio.global_position), 1.0, 90.0); continue
		if combattre(28.0): continue
		pousser_stick(Vector3.ZERO); axe(JOY_AXIS_RIGHT_X, 0.45); axe(JOY_AXIS_RIGHT_Y, 0.0); await recharger_si_calme()
		if j.sante < 55.0:
			var s = objet("Se soigner", j.global_position)
			if s and s.global_position.distance_to(j.global_position) < 20.0: var c = astar(j.global_position, poste(s.global_position)); if not c.is_empty(): await suivre(c, 0.8, 12.0); await utiliser(s, "soin"); dire("soin : vie %.0f" % j.sante)
	relacher(); dire("vie minimale %.0f" % mins); bilan_infectes("vagues", true)
	if morts > m0: dire("mort pendant l'appel : il faut le relancer"); while not j.vivant or mission.id() == "tenir": await image()

func e_ponton() -> void: mission._allumer_fusee(); await aller_a("ponton"); await une_etape(); if mission.finie(): await e_fin_suite()

func e_fin_suite() -> void:
	verif("fin : joueur bloqué", not j.actif); verif("fin : une caméra reste active pendant le fondu", get_viewport().get_camera_3d() != null, get_viewport().get_camera_3d())
	var s: float = j.sante; var v: bool = j.vivant; await attendre(8.0); verif("fin : le joueur n'est plus attaqué derrière l'écran", j.sante >= s and j.vivant == v, "vie %.0f -> %.0f, vivant %s" % [s, j.sante, j.vivant])

# ------------------------------------------------------------------ vérifications à part

func e_lieux() -> void:
	for n: String in ["maison", "maison_etage", "camp", "radio", "route", "ponton", "colline"]:
		var p: Vector3 = monde.lieu(n).origin; var h: float = monde.hauteur(p.x, p.z); var c: Dictionary = espace().intersect_ray(PhysicsRayQueryParameters3D.create(p + Vector3.UP * 0.6, p + Vector3.DOWN * 2.0, 1, [mission.radio.get_rid()])); var y: float = c.position.y if c else -99.0
		verif("lieu %s posé sur la surface" % n, absf(y - p.y) < 0.08 and p.y > h - 0.05, "%s terrain %.2f surface %.2f sur %s" % [r(p), h, y, nom_de(c.collider) if c else "rien"])
		if n != "radio": verif("lieu %s libre pour un corps debout" % n, libre_en(p, 0.34), "" if libre_en(p, 0.34) else obstacles(p))
	for q: Vector3 in monde.lieux_infectes():
		var li = libre_en(Vector3(q.x, sol_en(q.x, q.z), q.z), 0.3); if not li or q.y < 0.0: verif("lieu d'infectés %s" % r(q), false, obstacles(q))
	var d: Transform3D = monde.depart(); verif("départ libre", libre_en(d.origin, 0.34), r(d.origin))
	for o in mission.get_children():
		if not (o is StaticBody3D and o.has_method("texte_action")): continue
		var p: Vector3 = o.global_position; var bons = 0; var postes = 0; var qui = {}
		for ra: float in [0.8, 1.2, 1.6]: for k in 16:
			var q = p + Vector3(cos(k * TAU / 16), 0, sin(k * TAU / 16)) * ra; var bas: float = maxf(monde.hauteur(q.x, q.z), p.y - 1.4); var s: Dictionary = espace().intersect_ray(PhysicsRayQueryParameters3D.create(Vector3(q.x, p.y + 0.8, q.z), Vector3(q.x, bas - 0.3, q.z), 1))
			if not s: continue
			q.y = s.position.y
			if absf(q.y - p.y) > 1.3 or not libre_en(q, 0.36): continue
			postes += 1; var oeil = q + Vector3.UP * 1.66; var vis = (o.get_child(0) as Node3D).global_position; var h: Dictionary = espace().intersect_ray(PhysicsRayQueryParameters3D.create(oeil, oeil + (vis - oeil).normalized() * 2.5, 17, [j.get_rid()]))
			if h and h.collider == o: bons += 1
			elif h: qui[nom_de(h.collider)] = 1
		var s2: Dictionary = espace().intersect_ray(PhysicsRayQueryParameters3D.create(p + Vector3.UP * 0.5, p + Vector3.DOWN * 1.5, 1, [o.get_rid()]))
		var bx = BoxShape3D.new(); bx.size = ((o.get_child(o.get_child_count() - 1) if false else forme_de(o)).shape as BoxShape3D).size * 0.8; var qs = PhysicsShapeQueryParameters3D.new(); qs.shape = bx; qs.collision_mask = 1; qs.exclude = [o.get_rid()]; qs.transform = Transform3D(o.global_basis, forme_de(o).global_position + Vector3.UP * 0.05); var dans: Array = []; for h in espace().intersect_shape(qs, 5): dans.append(nom_de(h.collider))
		verif("objet « %s » visible et à portée" % o.texte_action(), bons >= 3, "%s, %d postes sur %d, écart au support %.2f m sur %s, masqué par %s, encastré dans %s" % [r(p), bons, postes, p.y - (s2.position.y if s2 else -99.0), nom_de(s2.collider) if s2 else "rien", qui.keys(), dans])

func forme_de(o: Node) -> CollisionShape3D: return o.find_children("*", "CollisionShape3D", true, false)[0]
func obstacles(p: Vector3) -> Array:
	var q = PhysicsShapeQueryParameters3D.new(); _cyl.radius = 0.34; q.shape = _cyl; q.collision_mask = 1; q.transform.origin = p + Vector3.UP * 1.08; var l: Array = []; for h in espace().intersect_shape(q, 5): l.append(nom_de(h.collider))
	return l

func e_intro() -> void:
	var titre: Node = null; var intro: Node = null; var ima = 0
	while titre == null and ima < 90: ima += 1; titre = enfant("titre.gd"); await image()
	if verif("écran titre présent, « Jouer » a le focus", titre != null and get_viewport().gui_get_focus_owner() is Button and get_viewport().gui_get_focus_owner().text == "Jouer"):
		var ft = t + float(opt.get("attente", "60")); await controler_camera(titre._cam, func() -> bool: return t > ft, "titre", func() -> int: return 0, func() -> Vector3: return monde.lieu("ponton").origin + Vector3.UP)
		verif("titre : le joueur n'est pas attaqué pendant 60 s d'attente", morts == 0 and degats == 0.0, "morts %d, dégâts %.0f" % [morts, degats])
		await taper(JOY_BUTTON_DPAD_DOWN); await taper(JOY_BUTTON_A); await attendre(0.5); verif("titre : Réglages s'ouvre et se voit", j.interface.pause_ouverte() and j.interface.visible and j.interface._pause.is_visible_in_tree(), "ouvert %s, interface visible %s" % [j.interface.pause_ouverte(), j.interface.visible])
		await taper(JOY_BUTTON_B); await attendre(0.5); verif("titre : rond referme les réglages", not get_tree().paused and titre._calque.visible and get_viewport().gui_get_focus_owner() is Button, "pause %s" % get_tree().paused)
		await taper(JOY_BUTTON_DPAD_UP); await taper(JOY_BUTTON_A)
	ima = 0
	while intro == null and ima < 90: ima += 1; intro = enfant("cinematique.gd"); await image()
	if intro == null: verif("intro présente", false, principal.get_children()); return
	var cam: Camera3D = intro.cam; var t0 = t; var du := 0.0; for pl: Dictionary in intro.plans: du += float(pl.duree)
	verif("intro : joueur sans caméra ni commandes", not j.actif and cam.current)
	await controler_camera(cam, func() -> bool: return not is_instance_valid(intro) or intro.fini or t - t0 > du + 15.0, "intro plan", func() -> int: return intro.i, func() -> Vector3: return intro.point(intro.plans[intro.i].vise))
	await attendre_mission(false); verif("intro : durée prévue", absf(t - t0 - du) < 2.5, "%.1f s pour %.1f" % [t - t0, du]); verif("après l'intro : caméra du joueur active", j.camera.current); verif("après l'intro : joueur indemne au départ", j.vivant and j.sante > 99.0 and morts == 0, "vie %.0f, morts %d, infecté le plus proche %.1f m" % [j.sante, morts, plus_proche()])

func plus_proche() -> float:
	var m = 999.0; for i: Node3D in get_tree().get_nodes_in_group("infectes"): if "etat" in i and i.etat != 7: m = minf(m, i.global_position.distance_to(j.global_position))
	return m

func enfant(f: String) -> Node:
	for c in principal.get_children(): if c.get_script() and str(c.get_script().resource_path).ends_with(f): return c
	return null

func controler_camera(cam: Camera3D, stop: Callable, titre: String, num: Callable, cible: Callable) -> void:
	var arbres = []; for k in monde.veg.arbres: for e: int in monde.veg.arbres[k]: for tr: Transform3D in monde.veg.arbres[k][e]: arbres.append([tr, e])
	var H: Array = monde.veg.H; var info = {}; var avant = cam.global_position
	while not stop.call():
		var i: int = num.call(); var p = cam.global_position; var s: Dictionary = info.get_or_add(i, {"sol": 1e9, "corps": {}, "feuilles": {}, "cache": 0, "n": 0, "de": p, "saute": 0.0, "qui": {}}); s.n += 1; s.a = p
		s.sol = minf(s.sol, p.y - maxf(monde.hauteur(p.x, p.z), 0.0)); if s.n > 1: s.saute = maxf(s.saute, p.distance_to(avant))
		var q = PhysicsShapeQueryParameters3D.new(); var sp = SphereShape3D.new(); sp.radius = 0.4; q.shape = sp; q.collision_mask = 1; q.transform.origin = p; for h in espace().intersect_shape(q, 4): s.corps[nom_de(h.collider)] = r(p)
		# feuillage sans collision : cône approché (rayon à la base 0,17 x hauteur, bouleau et pin plus hauts)
		for ar: Array in arbres:
			var tr: Transform3D = ar[0]; var dh = Vector2(tr.origin.x - p.x, tr.origin.z - p.z).length(); if dh > 6.0: continue
			var ha: float = H[ar[1]] * tr.basis.get_scale().y; var u = (p.y - tr.origin.y) / ha
			if u > 0.08 and u < 1.0 and dh < ha * 0.17 * (1.0 - u) + 0.3: s.feuilles["%s à %.1f m du tronc %s" % [monde.veg.ARBRES[ar[1]], dh, r(tr.origin)]] = int(s.feuilles.get("%s à %.1f m du tronc %s" % [monde.veg.ARBRES[ar[1]], dh, r(tr.origin)], 0)) + 1
		var ci: Vector3 = cible.call(); var h: Dictionary = espace().intersect_ray(PhysicsRayQueryParameters3D.create(p, ci, 1)); if h and h.position.distance_to(ci) > 4.0: s.cache += 1; s.qui[nom_de(h.collider)] = "%.0f m" % h.position.distance_to(p)
		avant = p; await image()
	for i: int in info:
		var s: Dictionary = info[i]; dire(titre + " %d : %d images, de %s à %s, saut max par image %.2f m, cible cachée %d%% %s" % [i + 1, s.n, r(s.de), r(s.a), s.saute, 100 * s.cache / s.n, s.qui])
		verif(titre + " %d : caméra au-dessus du sol et hors des corps" % (i + 1), s.sol > 0.3 and s.corps.is_empty(), "hauteur min %.2f m, corps %s" % [s.sol, s.corps]); verif(titre + " %d : caméra hors du feuillage (estimé)" % (i + 1), s.feuilles.is_empty(), s.feuilles)

func e_escalier() -> void:
	await tricher(monde.lieu("maison").origin, local(Vector3(-0.2, 0.3, -1.6)), "rez-de-chaussée"); await attendre(12.0)      # le temps de cuire les tuiles
	mission._aller(Recit.rang("recepteur")); await image(); combat = false; await etage(mission._quete["recepteur"]); if j.global_position.y < monde.lieu("maison").origin.y + 2.0: return
	combat = false; await image()
	for s: Array in [["maison", monde.lieu("maison").origin, 40.0], ["dehors, devant la porte", local(Vector3(-0.2, 0.0, 8.0)), 60.0]]:
		if not j.vivant or j.global_position.y < monde.lieu("maison").origin.y + 2.0: await tricher(monde.lieu("maison_etage").origin, local(Vector3.ZERO), "retour à l'étage")
		var p: Vector3 = s[1]; p.y = maxf(p.y, sol_en(p.x, p.z)) if s[0] != "maison" else p.y
		dire("TRICHE : infecté placé (%s) en %s par la file normale de la meute, but = joueur" % [s[0], r(p)]); var avant = {}; for i in get_tree().get_nodes_in_group("infectes"): avant[i] = 1
		meute._file.append([p + Vector3.UP * 0.05, j.global_position, p]); var inf: Node3D = null; var t0 = t; var ym = -99.0; var arr = -1.0; var trace: Array = []; var s0: float = j.sante; var pr = 0.0
		while t - t0 < float(s[2]):
			await image()
			if inf == null: for i in get_tree().get_nodes_in_group("infectes"): if not avant.has(i): inf = i
			if inf == null or not is_instance_valid(inf): continue
			ym = maxf(ym, inf.global_position.y); if t - t0 > pr: pr += 4.0; trace.append("%s %s" % [r((monde.lieux.get_node("Maison") as Node3D).global_transform.affine_inverse() * inf.global_position), inf.nom_etat()])
			if arr < 0.0 and inf.global_position.distance_to(j.global_position) < 2.2: arr = t - t0; if j.sante < s0: break
			if j.sante < s0: break
		verif("un infecté monte l'escalier depuis %s" % s[0], arr >= 0.0, "arrivé en %.1f s, y max %.2f, blessure %.0f ; trajet (repère maison) %s" % [arr, ym, s0 - j.sante, trace])
		if is_instance_valid(inf): inf.toucher(999.0, inf.global_position + Vector3.UP * 1.6, Vector3.FORWARD, "Head", 1.0)
		await attendre(1.0)
	combat = true
	debut("redescendre et sortir de la maison"); await sortir(); fin(Vector2(j.global_position.x, j.global_position.z).distance_to(Vector2(local(Vector3(-0.2, 0, 6)).x, local(Vector3(-0.2, 0, 6)).z)) < 2.0, r(j.global_position))

func e_actif() -> void:
	await attendre(1.5); j.actif = false; await image(); var p = j.global_position; var l: float = j._lacet; var m: Array = j.munitions.duplicate(); combat = false
	axe(JOY_AXIS_LEFT_Y, -1.0); axe(JOY_AXIS_RIGHT_X, 1.0); axe(JOY_AXIS_TRIGGER_RIGHT, 1.0); await attendre(0.5); await taper(JOY_BUTTON_A); await taper(JOY_BUTTON_START); await taper(JOY_BUTTON_B); await taper(JOY_BUTTON_X); await attendre(1.0)
	verif("actif=false : ni marche, ni regard, ni tir, ni pause", j.global_position.distance_to(p) < 0.05 and absf(j._lacet - l) < 0.001 and j.munitions == m and not get_tree().paused and not j.accroupi, "déplacement %.3f, lacet %.4f, pause %s, accroupi %s" % [j.global_position.distance_to(p), j._lacet - l, get_tree().paused, j.accroupi]); verif("actif=false : interface et caméra coupées", not j.interface.visible and not j.camera.current)
	relacher(); await attendre(0.2); j.actif = true; await image(); verif("actif=true : tout revient", j.interface.visible and j.camera.current); axe(JOY_AXIS_LEFT_Y, -1.0); await attendre(1.0); relacher(); verif("le joueur remarche", j.global_position.distance_to(p) > 0.8, j.global_position.distance_to(p)); combat = true
	await taper(JOY_BUTTON_START); await attendre(0.3); var pa = get_tree().paused; var d: float = mission.duree; await attendre(1.0); verif("Options ouvre la pause et arrête la mission", pa and absf(mission.duree - d) < 0.05); await taper(JOY_BUTTON_START); await attendre(0.3); verif("Options referme la pause", not get_tree().paused)

func e_mort() -> void:
	await aller_a("retour"); dire("TRICHE : dégâts de 200 envoyés par toucher()"); var p = j.global_position; mission._reprise_ici = j.global_transform; var e: int = mission.etape; var m0: int = mission.morts; j.toucher(200.0, p + Vector3.UP, Vector3.RIGHT, "", 1.0); await image()
	verif("mort signalée", not j.vivant and mission.morts == m0 + 1); axe(JOY_AXIS_LEFT_Y, -1.0); await attendre(2.0); verif("mort : plus de commandes", Vector2(j.global_position.x - p.x, j.global_position.z - p.z).length() < 1.0); relacher(); await attendre(5.0)
	verif("réapparition au début de l'étape", j.vivant and j.sante >= 99.0 and mission.etape >= e and j.global_position.distance_to(p) < 3.0, "%s, étape %s" % [r(j.global_position), mission.id()])
	await e_rejouer_direct()

func e_rejouer() -> void:
	await e_ponton(); if mission.finie(): await e_rejouer_suite()
func e_rejouer_direct() -> void:
	dire("TRICHE : _terminer() appelé pour afficher l'écran de fin"); mission._terminer(); await attendre(3.0); await e_rejouer_suite()

func e_rejouer_suite() -> void:
	var vieux = principal; var ob = Performance.get_monitor(Performance.OBJECT_COUNT); var orph = Performance.get_monitor(Performance.OBJECT_ORPHAN_NODE_COUNT); var me = Performance.get_monitor(Performance.MEMORY_STATIC) / 1048576.0
	var f = get_viewport().gui_get_focus_owner(); verif("écran de fin : « Rejouer » a le focus", f is Button and (f as Button).text == "Rejouer", f)
	await taper(JOY_BUTTON_A); var n = 0
	while is_instance_valid(vieux) and n < 60: n += 1; await get_tree().process_frame
	if not verif("« Rejouer » (croix) recharge la scène", not is_instance_valid(vieux)): return
	var t0 = Time.get_ticks_msec(); await charger(false); await attendre_mission(false); await attendre(3.0)
	verif("nouvelle partie propre", mission != null and mission.etape == 0 and mission.tues == 0 and j.sante >= 99.0 and j.actif and j.camera.current and not get_tree().paused and get_tree().get_nodes_in_group("joueur").size() == 1, "rechargement %d ms, objets %d -> %d, orphelins %d -> %d, mémoire %.0f -> %.0f Mo, infectés %d, souris %d" % [Time.get_ticks_msec() - t0, ob, Performance.get_monitor(Performance.OBJECT_COUNT), orph, Performance.get_monitor(Performance.OBJECT_ORPHAN_NODE_COUNT), me, Performance.get_monitor(Performance.MEMORY_STATIC) / 1048576.0, get_tree().get_nodes_in_group("infectes").size(), Input.mouse_mode])
	var p = j.global_position; combat = false; axe(JOY_AXIS_LEFT_Y, -1.0); await attendre(1.5); relacher(); combat = true; verif("nouvelle partie : le joueur marche", j.global_position.distance_to(p) > 1.0, j.global_position.distance_to(p))
	await attendre(12.0); verif("nouvelle partie : carte des infectés recuite", meute.navigation.regions.size() > 5, meute.navigation.regions.size())

func marcher(vers: Vector3, s: float, arret: Callable = Callable()) -> void:
	var f = t + s
	while t < f:
		await image(); if not j.vivant: continue
		var v = vers; v.y = j.camera.global_position.y; regarder(v, 4.0); var d = vers - j.global_position; d.y = 0.0; pousser_stick(d); if d.length() < 1.5 or (arret.is_valid() and arret.call()): break
	relacher()

func e_eau() -> void:
	combat = false; var po: Vector3 = monde.lieu("ponton").origin; var c = Vector3(-72, 0, 48); var riv = po; var d = c - po; d.y = 0.0; d = d.normalized()
	await tricher(po - d * 22.0 + Vector3.UP * (sol_en((po - d * 22.0).x, (po - d * 22.0).z) - po.y), c, "berge derrière le ponton, décalée")
	var dep = j.global_position + d.cross(Vector3.UP) * 6.0; await marcher(dep, 6.0); dep = j.global_position; debut("eau : marcher puis nager vers le milieu du lac"); var ymin = [99.0]; await marcher(c, 45.0, func() -> bool: ymin[0] = minf(ymin[0], j.global_position.y); return false)
	fin(j.en_nage and j.sante >= 99.0 and sous_terrain == _m.st, "position %s, fond %.1f, œil à %.2f m de la surface, y min %.2f, nage %s" % [r(j.global_position), monde.hauteur(j.global_position.x, j.global_position.z), j.camera.global_position.y, ymin[0], j.en_nage]); debut("eau : tir impossible puis retour à la berge")
	var m: int = j.munitions[0]; axe(JOY_AXIS_TRIGGER_RIGHT, 1.0); await attendre(0.6); axe(JOY_AXIS_TRIGGER_RIGHT, 0.0); await marcher(dep, 60.0); fin(not j.en_nage and j.munitions[0] == m and j.global_position.y > 0.0, r(j.global_position))
	debut("eau : tomber du ponton et rejoindre la berge à la nage"); await tricher(po, c, "bout du ponton"); await marcher(po + d * 6.0, 5.0); var nage: bool = j.en_nage; var la: Vector3 = d.cross(Vector3.UP) * 6.0; await marcher(po + d * 5.0 + la, 15.0); await marcher(po - d * 22.0 + la, 50.0); fin(nage and not j.en_nage, "%s nage au départ %s" % [r(j.global_position), nage]); combat = true

func e_bord() -> void:
	combat = false
	for b: Array in [["est", Vector3(180, 0, 10), Vector3(260, 0, 10)], ["ouest", Vector3(-185, 0, 48), Vector3(-260, 0, 48)], ["nord", Vector3(60, 0, -185), Vector3(60, 0, -260)], ["sud", Vector3(40, 0, 185), Vector3(40, 0, 260)], ["route sud", Vector3(116, 0, 180), Vector3(119, 0, 280)]]:
		var p: Vector3 = b[1]; p.y = sol_en(p.x, p.z) + 0.1; await tricher(p, b[2], "bord " + b[0]); debut("bord " + b[0]); await marcher(b[2], 14.0); var q = j.global_position
		fin(maxf(absf(q.x), absf(q.z)) < 199.0 and sous_terrain == _m.st and j.vivant, "arrêté en %s, terrain %.2f" % [r(q), monde.hauteur(q.x, q.z)])
	combat = true

## Diagnostic : recuit la tuile de la maison avec d'autres réglages, sur une carte à part, et cherche le chemin porte -> étage.
func e_diagnav() -> void:
	await tricher(monde.lieu("maison").origin, local(Vector3(-0.2, 0.3, -1.6)), "rez-de-chaussée"); await attendre(12.0)
	var nav: Node = meute.navigation; var a: Vector3 = local(Vector3(-0.2, 0.05, 6.5)); var b: Vector3 = monde.lieu("maison").origin; var e: Vector3 = monde.lieu("maison_etage").origin; var ca: RID = monde.get_world_3d().navigation_map
	dire("tuiles prêtes %d, maison prête %s, étage prêt %s" % [nav.regions.size(), nav.prete_en(b), nav.prete_en(e)])
	for q: Array in [["dehors", a], ["rez-de-chaussée", b], ["pied escalier", local(Vector3(3.7, 0.3, -3.1))], ["milieu escalier", local(Vector3(1.2, 1.8, -3.1))], ["haut escalier", local(Vector3(-1.3, 3.15, -3.1))], ["étage", e]]:
		var c: Vector3 = NavigationServer3D.map_get_closest_point(ca, q[1]); dire("  carte du jeu, point %s %s : maillage le plus proche à %.2f m, %s" % [q[0], r(q[1]), c.distance_to(q[1]), r(c)])
	for q: Array in [["dehors->rdc", a, b], ["rdc->étage", b, e], ["dehors->étage", a, e]]:
		var c: PackedVector3Array = NavigationServer3D.map_get_path(ca, q[1], q[2], true, 1); dire("  carte du jeu %s : %d points, finit à %.2f m du but" % [q[0], c.size(), c[c.size() - 1].distance_to(q[2]) if c.size() else -1.0])
	var src = NavigationMeshSourceGeometryData3D.new(); var f = PackedVector3Array(); var o: Vector3 = b
	for z in range(-14, 14): for x in range(-14, 14):
		var g := []; for k: Vector2 in [Vector2(0, 0), Vector2(1, 0), Vector2(0, 1), Vector2(1, 1)]: var u: Vector2 = Vector2(o.x + x, o.z + z) + k; g.append(Vector3(u.x, monde.hauteur(u.x, u.y), u.y))
		f.append_array([g[0], g[1], g[2], g[1], g[3], g[2]])
	src.add_faces(f, Transform3D.IDENTITY); var q2 = PhysicsShapeQueryParameters3D.new(); var bo = BoxShape3D.new(); bo.size = Vector3(28, 20, 28); q2.shape = bo; q2.collision_mask = 1; q2.transform.origin = o; for h in espace().intersect_shape(q2, 1024): nav._ajouter(src, h)
	for re: Array in [[0.25, 0.5, 0.25], [0.25, 0.25, 0.25], [0.15, 0.3, 0.15], [0.15, 0.3, 0.25], [0.125, 0.25, 0.125], [0.1, 0.3, 0.1]]:
		var m = NavigationMesh.new(); m.cell_size = re[0]; m.cell_height = re[2]; m.agent_radius = re[1]; m.agent_height = 1.75; m.agent_max_climb = 0.5; m.agent_max_slope = 48.0; m.region_min_size = 4.0; m.edge_max_error = 1.0; m.detail_sample_distance = 3.0
		var t0 = Time.get_ticks_msec(); NavigationServer3D.bake_from_source_geometry_data(m, src); t0 = Time.get_ticks_msec() - t0
		var carte: RID = NavigationServer3D.map_create(); NavigationServer3D.map_set_cell_size(carte, re[0]); NavigationServer3D.map_set_cell_height(carte, re[2]); NavigationServer3D.map_set_active(carte, true); var reg: RID = NavigationServer3D.region_create(); NavigationServer3D.region_set_map(reg, carte); NavigationServer3D.region_set_navigation_mesh(reg, m); await attendre(0.5)
		var s := ""; for q: Array in [["dehors->rdc", a, b], ["rdc->étage", b, e]]: var c: PackedVector3Array = NavigationServer3D.map_get_path(carte, q[1], q[2], true, 1); s += "%s finit à %.2f m (%d pts) ; " % [q[0], c[c.size() - 1].distance_to(q[2]) if c.size() else -1.0, c.size()]
		dire("  essai cellule %.3f rayon %.2f hauteur de cellule %.3f : %s cuisson %d ms, %d polygones" % [re[0], re[1], re[2], s, t0, m.get_polygon_count()]); NavigationServer3D.free_rid(reg); NavigationServer3D.free_rid(carte)

func corriger_nav() -> void:
	if opt.get("nav", "") != "corrigee": return
	dire("NAVIGATION DE REMPLACEMENT (essais_partie/nav_corrigee.gd), pas celle du jeu"); await get_tree().physics_frame
	if meute.navigation: meute.navigation.queue_free()
	var ca: RID = monde.get_world_3d().navigation_map; NavigationServer3D.map_set_cell_size(ca, 0.125); NavigationServer3D.map_set_cell_height(ca, 0.125)
	var n: Node = load("res://essais_partie/nav_corrigee.gd").new(); meute.navigation = n; meute.add_child(n); n.suivi = j; n.demarrer(monde)

## Appui sur croix (saut) juste au moment où l'écran de fin arrive.
func e_fincroix() -> void:
	dire("TRICHE : _terminer() appelé"); mission._terminer(); await attendre(0.3); var v: Node = principal; btn(JOY_BUTTON_A, true); await get_tree().process_frame; await get_tree().process_frame; btn(JOY_BUTTON_A, false)
	for i in 10: await get_tree().process_frame
	verif("croix 0,3 s après l'arrivée ne ferme pas l'écran de fin", is_instance_valid(v)); await charger(false)

## Passage entre les sacs de sable du camp.
func e_sacs() -> void:
	var l: Array = []; for n in monde.lieux.get_children(): if str(n.name).begins_with("bh_sacs") or (n.get_child_count() and str(n.get_child(0).scene_file_path).contains("bh_sacs")): l.append(n)
	for n: Node3D in l: dire("sacs %s : haut %.2f m, boîte %s" % [r(n.global_position), n.get_meta("haut", -1.0), n.find_children("*", "CollisionShape3D", true, false)[0].shape.get("size")])
	for k in 60:
		var a: float = -2.75 + k * 0.045; var q := Vector3(46 - 2.5 + cos(a) * 9.2, 0, 86 + 1.0 + sin(a) * 9.2); q.y = monde.hauteur(q.x, q.z); var g = 0.1; while g < 1.0 and libre_en(q, g): g += 0.02
		if g > 0.12: dire("  arc %.2f %s : rayon libre %.2f m (joueur 0,34)" % [a, r(q), g])
