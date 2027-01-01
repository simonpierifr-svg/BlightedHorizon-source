class_name Guidage
extends CanvasLayer
## Repère à suivre (il avance le long des sentiers), distance restante, carton de chapitre, aide des touches, jauge de l'appel.

const AVANCE := 20.0                 ## m : le repère se tient à cette distance devant, sur le chemin
const PAS := 3.0
var monde: Node3D
var joueur: Node3D
var _toile: Control
var _carte := AStar2D.new()
var _but: Vector3
var _objet: Node3D
var _actif: bool = false
var _rayon: float = 0.0
var _point: Vector3
var _affiche := Vector3.INF
var _reste: float = 0.0
var _t_route: float = 0.0
var _insiste: float = 0.0
var _al: float = 0.0
var _chap := ["", ""]
var _t_chap: float = 99.0
var _lecons: Array = []
var _t_lecon: float = 0.0
var _fait: float = -1.0
var _jauge := ""
var _k_jauge: float = 0.0

func lancer(m: Node3D, j: Node3D) -> void:
	monde = m
	joueur = j
	layer = 6
	_toile = Control.new()
	_toile.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_toile.set_anchors_preset(Control.PRESET_FULL_RECT)
	_toile.draw.connect(_dessiner)
	add_child(_toile)
	var r: Variant = monde.get("relief")
	if r == null or not "chemins" in r:
		return
	for c: PackedVector2Array in r.chemins:
		var avant := -1
		for i in range(0, c.size(), int(PAS / 0.5)):
			var n := _carte.get_point_count()
			var pres := _carte.get_closest_point(c[i]) if n > 0 else -1
			_carte.add_point(n, c[i])
			if avant >= 0:
				_carte.connect_points(avant, n)
			if pres >= 0 and pres != avant and _carte.get_point_position(pres).distance_to(c[i]) < 6.0:
				_carte.connect_points(pres, n)
			avant = n

func viser(p: Vector3, _precis: bool = false, rayon: float = 0.0) -> void:
	_objet = null
	_but = p
	_rayon = rayon
	_partir()

func suivre(o: Node3D) -> void:
	_objet = o
	_rayon = 0.0
	if o == null:
		effacer()
		return
	_but = o.global_position
	_partir()

func _partir() -> void:
	_actif = true
	_affiche = Vector3.INF
	_insiste = 4.0
	_route()

func effacer() -> void:
	_actif = false
	_objet = null

func reste() -> float:
	return _reste if _actif else 0.0

func insister() -> void:
	_insiste = 6.0

func chapitre(n: int, titre: String) -> void:
	_chap = ["" if n == 0 or n >= 6 else "Chapitre %d" % n, titre]
	_t_chap = 0.0

func apprendre(l: Array) -> void:
	_lecons = l.duplicate()
	_t_lecon = -2.5
	_fait = -1.0

func jauge(t: String, k: float) -> void:
	_jauge = t
	_k_jauge = k

func _sol(p: Vector2) -> float:
	return float(monde.call("hauteur", p.x, p.y)) if monde.has_method("hauteur") else 0.0

## Prochain point à suivre et distance totale, par les sentiers quand ils sont plus sûrs que la ligne droite.
func _route() -> void:
	if not _actif or joueur == null:
		return
	if _objet:
		if not is_instance_valid(_objet):
			effacer()
			return
		_but = _objet.global_position
	var p := joueur.global_position
	var a := Vector2(p.x, p.z)
	var b := Vector2(_but.x, _but.z)
	var direct := a.distance_to(b)
	_reste = direct
	_point = _but + Vector3.UP * (0.45 if _objet else 1.6)
	var maison: Node3D = monde.lieux.get_node_or_null("Maison") if "lieux" in monde and monde.lieux else null
	if maison and direct < 16.0 and absf(_but.y - p.y) > 1.9:
		# un étage d'écart : d'abord l'escalier
		var q := maison.global_transform.affine_inverse() * p
		if q.y < 1.9:
			_point = maison.global_transform * (Vector3(3.9, 1.2, -2.0) if Vector2(q.x - 3.9, q.z + 2.0).length() > 1.3 and q.x > -3.0 and q.z > -2.6 else Vector3(-1.2, 3.9, -3.0))
		else:
			_point = maison.global_transform * (Vector3(-1.2, 4.2, -3.0) if Vector2(q.x + 1.2, q.z + 3.0).length() > 1.3 and q.y > 2.9 else Vector3(3.9, 1.2, -3.0))
		return
	if _carte.get_point_count() == 0 or direct < 30.0:
		return
	var ia := _carte.get_closest_point(a)
	var ib := _carte.get_closest_point(b)
	var c := _carte.get_point_path(ia, ib)
	if c.size() < 2:
		return
	var l := a.distance_to(c[0])
	var total := l + b.distance_to(c[c.size() - 1])
	for i in c.size() - 1:
		total += c[i].distance_to(c[i + 1])
	_reste = total
	if total > direct * 2.6 and direct < 60.0:
		return
	# loin du sentier : on y revient en biais, sinon on avance dessus
	var k := 0
	var fait := 0.0
	while k < c.size() - 1 and fait < maxf(AVANCE, l * 0.7):
		fait += c[k].distance_to(c[k + 1])
		k += 1
	_point = Vector3(c[k].x, _sol(c[k]) + 1.6, c[k].y)
	if k == c.size() - 1:
		_point = _but + Vector3.UP * (0.45 if _objet else 1.6)

func _process(d: float) -> void:
	if joueur == null:
		return
	_t_route -= d
	if _t_route <= 0.0:
		_t_route = 0.3
		_route()
	_affiche = _point if _affiche == Vector3.INF or _affiche.distance_to(_point) > 60.0 else _affiche.lerp(_point, 1.0 - exp(-d * 3.0))
	_t_chap += d
	_insiste -= d
	var v: float = 0.0
	if _actif and joueur.get("vivant") != false and joueur.get("actif") != false:
		v = 1.0
		if "visee" in joueur and float(joueur.get("visee")) > 0.3:
			v = 0.18
		elif _insiste <= 0.0:
			v = 0.72
	_al = move_toward(_al, v, d * 3.0)
	_lecon(d)
	_toile.queue_redraw()

const GESTES: Dictionary = {"avancer": ["avancer", "reculer", "gauche", "droite"], "regarder": ["regarder_haut", "regarder_bas", "regarder_gauche", "regarder_droite"], "objet_suivant": ["objet_suivant", "objet_precedent"]}

func _lecon(d: float) -> void:
	if _lecons.is_empty() or joueur.get("actif") == false:
		return
	_t_lecon += d
	if _t_lecon < 0.0:
		return
	if _fait < 0.0 and _t_lecon > 0.6:
		var bouge: bool = str(_lecons[0][0]) == "regarder" and Input.get_last_mouse_velocity().length() > 60.0
		for a: String in GESTES.get(_lecons[0][0], [_lecons[0][0]]):
			bouge = bouge or InputMap.has_action(a) and Input.is_action_pressed(a)
		if bouge:
			_fait = 0.0
	if _fait >= 0.0:
		_fait += d
	if _fait > 0.9 or _t_lecon > 14.0:
		_lecons.pop_front()
		_t_lecon = -0.5
		_fait = -1.0

# ------------------------------------------------------------------ dessin
func _dessiner() -> void:
	var e := _toile.size
	var k := maxf(0.4, e.y / 1080.0)
	_toile.draw_set_transform(Vector2.ZERO, 0.0, Vector2.ONE * k)
	e /= k
	var f := ThemeDB.fallback_font
	if _al > 0.01 and _affiche != Vector3.INF:
		_repere(e, f, k)
	if _t_chap < 6.0:
		var a := smoothstep(0.6, 1.8, _t_chap) * (1.0 - smoothstep(4.6, 6.0, _t_chap))
		for o: Array in [[Vector2(2, 2), Color(0, 0, 0, 0.6 * a)], [Vector2.ZERO, Color(0.90, 0.87, 0.80, a)]]:
			if _chap[0] != "":
				_toile.draw_string(f, Vector2(0, 236) + o[0], _chap[0], HORIZONTAL_ALIGNMENT_CENTER, e.x, 24, Color(o[1], a * 0.8))
			_toile.draw_string(f, Vector2(0, 300) + o[0], _chap[1], HORIZONTAL_ALIGNMENT_CENTER, e.x, 58, o[1])
	if not _lecons.is_empty() and _t_lecon > 0.0 and joueur.get("actif") != false and joueur.get("vivant") != false:
		var a := clampf(_t_lecon * 3.0, 0.0, 1.0) * (1.0 - clampf((_fait - 0.4) * 2.0, 0.0, 1.0))
		var l := Touches.largeur(_lecons[0][0])
		var p := Vector2(64 + l * 0.5, 178)
		Touches.dessiner(_toile, p, _lecons[0][0], a)
		_toile.draw_string(f, p + Vector2(l * 0.5 + 15, 9), _lecons[0][1], HORIZONTAL_ALIGNMENT_LEFT, -1, 21, Color(0, 0, 0, 0.6 * a))
		_toile.draw_string(f, p + Vector2(l * 0.5 + 14, 8), _lecons[0][1], HORIZONTAL_ALIGNMENT_LEFT, -1, 21, Color(0.60, 0.80, 0.55, a) if _fait >= 0.0 else Color(0.90, 0.89, 0.85, a))
	if _jauge != "":
		var r := Rect2(e.x * 0.5 - 170, 66, 340, 5)
		_toile.draw_string(f, Vector2(r.position.x, 54), _jauge, HORIZONTAL_ALIGNMENT_CENTER, 340, 20, Color(0.90, 0.87, 0.80, 0.9))
		_toile.draw_rect(r, Color(0, 0, 0, 0.5))
		_toile.draw_rect(Rect2(r.position, Vector2(340 * clampf(_k_jauge, 0.0, 1.0), 5)), Color(0.86, 0.60, 0.28, 0.95))

func _repere(e: Vector2, f: Font, k: float) -> void:
	var c := get_viewport().get_camera_3d()
	if c == null:
		return
	if e.x < 400.0 or e.y < 300.0:
		return
	var m := 90.0
	var l := c.global_transform.affine_inverse() * _affiche
	var dedans := l.z < -0.05
	var p := c.unproject_position(_affiche) / k if dedans else Vector2.ZERO
	dedans = dedans and Rect2(m, m, e.x - 2 * m, e.y - 2 * m - 60).has_point(p)
	var dir := Vector2.ZERO
	if not dedans:
		# hors de l'écran : flèche au bord, du côté où tourner
		dir = Vector2(l.x, -l.y * 0.4 if l.z < 0.0 else 0.0)
		dir = Vector2.RIGHT if dir.length() < 0.01 else dir.normalized()
		var h := e * 0.5 - Vector2(m, m + 60)
		p = e * 0.5 + dir * minf(h.x / maxf(absf(dir.x), 0.001), h.y / maxf(absf(dir.y), 0.001))
	var t := Color(0.93, 0.74, 0.40, _al)
	var s := 9.0 * (1.0 + 0.35 * maxf(0.0, sin(_insiste * 5.0)) if _insiste > 0.0 else 1.0)
	for o: Array in [[s + 2.5, Color(0, 0, 0, 0.55 * _al)], [s, t]]:
		var q: float = o[0]
		_toile.draw_colored_polygon(PackedVector2Array([p + Vector2(0, -q), p + Vector2(q, 0), p + Vector2(0, q), p + Vector2(-q, 0)]), o[1])
	if not dedans:
		var g := dir.orthogonal()
		_toile.draw_colored_polygon(PackedVector2Array([p + dir * 30.0, p + dir * 17.0 + g * 8.0, p + dir * 17.0 - g * 8.0]), t)
	var d := maxf(0.0, _reste - _rayon)
	if d > 3.0:
		var x := "%d m" % (int(d) if d < 30.0 else int(d / 5.0) * 5)
		_toile.draw_string(f, p + Vector2(-59, 35), x, HORIZONTAL_ALIGNMENT_CENTER, 120, 18, Color(0, 0, 0, 0.7 * _al))
		_toile.draw_string(f, p + Vector2(-60, 34), x, HORIZONTAL_ALIGNMENT_CENTER, 120, 18, Color(0.93, 0.90, 0.84, _al))
