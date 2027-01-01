class_name Casse
extends Node3D
## Chef d'orchestre de la destruction : débris, poussière, sons, souffle des explosions, feu, chemins des infectés, sauvegarde.
## Chaque chose cassable possède toucher(degats, point, direction, os, force) comme le reste du jeu.

const TIR := 1 << 9           ## couche vue par les balles et les débris seulement (bois, tuiles, fenêtres)
const DEBRIS := 1 << 10       ## couche des débris
static var moi: Casse
var monde: Node3D; var lieux: Node3D; var effets: EffetsTir
var mat_pierre: ShaderMaterial
var parts: Array[Node] = []   ## murs, structure, objets, arbres : tout ce qui a etat_casse()/restaurer()
var max_debris := 160
signal appuis_changes          ## une case de mur a entièrement disparu
var casses := 0
var _debris: Array[RigidBody3D] = []; var _eveil: Array[Node] = []; var _perces := {}; var _dedans := {}
var _nav: Array[Vector3] = []; var _t_nav := 0.0; var _t_objets := 0.0; var _ruptures: Array[Vector3] = []; var _son_t := {}; var _restaure := false

## À appeler une fois le monde prêt.
static func armer(m: Node3D) -> Casse:
	var c := Casse.new(); c.name = "Casse"; c.monde = m; c.lieux = m.get("lieux"); moi = c; m.add_child(c); return c

func _init() -> void: moi = self
func _ready() -> void:
	effets = EffetsTir.new(); add_child(effets); mat_pierre = interieur("pierre_taillee")
	for i in 5: effets._ajoute("nuage", effets._particules_fumee(16, 2.6, 0.55, 1.3, 1.5))
	if lieux == null: return
	for n: Node in lieux.find_children("*", "", true, false):
		if n is CasseMur: n.casse = self; n.add_to_group("casse"); parts.append(n)
	for f: String in ["res://casse/structure.gd", "res://casse/objets.gd", "res://casse/arbres.gd"]:
		if ResourceLoader.exists(f): (load(f) as GDScript).armer(self)
	perce(lieux.bati(1.0))

func _exit_tree() -> void: if moi == self: moi = null

# ------------------------------------------------------------------ matières
## Intérieur visible d'une matière cassée : bois, metal, beton, pierre, sable, carton, tissu, plastique, terre
func interieur(nom: String) -> Material:
	if _dedans.has(nom): return _dedans[nom]
	var m: Material
	match nom:
		"bois": m = lieux.bati(2.0, {"echelle": 0.8, "mousse": 0.0, "teinte": Color(1.45, 1.36, 1.18)})
		"metal": m = lieux.bati(5.0, {"echelle": 0.9, "mousse": 0.0})
		"pierre_taillee", "beton", "pierre", "sable", "terre":
			var s := ShaderMaterial.new(); s.shader = load("res://casse/shaders/matiere.gdshader"); s.set_shader_parameter("tex_a", load("res://monde/textures/sol_a.png")); s.set_shader_parameter("tex_n", load("res://monde/textures/sol_n.png"))
			if nom != "pierre_taillee": s.set_shader_parameter("couche", {"beton": 5.0, "pierre": 6.0, "sable": 5.0, "terre": 2.0}[nom]); s.set_shader_parameter("teinte", {"beton": Color(0.50, 0.49, 0.46), "pierre": Color(0.42, 0.40, 0.37), "sable": Color(0.58, 0.49, 0.35), "terre": Color(0.3, 0.24, 0.18)}[nom])
			m = s
		_:
			var s := StandardMaterial3D.new(); s.albedo_color = {"carton": Color(0.50, 0.38, 0.25), "tissu": Color(0.26, 0.25, 0.19), "plastique": Color(0.75, 0.74, 0.70), "fer": Color(0.16, 0.085, 0.05)}.get(nom, Color(0.06, 0.06, 0.06)); s.roughness = 0.9; m = s
	_dedans[nom] = m; return m

func perce(m: ShaderMaterial) -> ShaderMaterial:
	if not _perces.has(m): var p: ShaderMaterial = m.duplicate(); p.shader = load("res://casse/shaders/enduit_perce.gdshader"); _perces[m] = p
	return _perces[m]

# ------------------------------------------------------------------ débris
const SONS := {"bois": ["barricade/Break", -2.0, 1.0], "pierre": ["steps/Stone", 1.0, 0.72], "tuile": ["steps/Stone", -2.0, 1.5], "metal": ["barricade/Hammer", -4.0, 0.7], "verre": ["", 0.0, 1.0], "terre": ["steps/Grass", 0.0, 0.7]}
const SON_DE := {"beton": "pierre", "sable": "terre", "carton": "terre", "tissu": "terre", "plastique": "bois"}

## Lance un morceau. `boite` = taille d'une forme simple, ou `forme` = enveloppe toute prête. Coupé du budget si trop nombreux.
func debris(m: Mesh, t: Transform3D, v: Vector3, masse: float, matiere: String, boite := Vector3.ZERO, forme: Shape3D = null, mats: Array = [], base := Basis.IDENTITY) -> RigidBody3D:
	if _restaure or m == null or m.get_surface_count() == 0: return null
	while _debris.size() >= max_debris: _retirer_debris(_debris.pop_front())
	var r := RigidBody3D.new(); r.mass = clampf(masse, 0.2, 400.0); r.collision_layer = DEBRIS; r.collision_mask = 1 | TIR | DEBRIS; r.set_meta("matiere", matiere); r.angular_damp = 0.6; r.linear_damp = 0.05; r.continuous_cd = masse < 3.0
	var ph := PhysicsMaterial.new(); ph.friction = 0.85; ph.bounce = 0.12; r.physics_material_override = ph
	var e := MeshInstance3D.new(); e.mesh = m; e.basis = base; e.gi_mode = GeometryInstance3D.GI_MODE_DISABLED; e.visibility_range_end = 70.0
	for i in mats.size(): if mats[i]: e.set_surface_override_material(i, mats[i])
	r.add_child(e); var c := CollisionShape3D.new()
	if forme: c.shape = forme
	else: var b := BoxShape3D.new(); b.size = (boite if boite != Vector3.ZERO else m.get_aabb().size).max(Vector3.ONE * 0.02); c.shape = b
	r.add_child(c); r.transform = t; add_child(r); r.linear_velocity = v + Vector3(randf_range(-0.4, 0.4), randf_range(0.0, 0.6), randf_range(-0.4, 0.4)); r.angular_velocity = Vector3(randf_range(-5, 5), randf_range(-5, 5), randf_range(-5, 5)) / maxf(1.0, pow(r.mass, 0.33))
	r.contact_monitor = true; r.max_contacts_reported = 1; r.body_entered.connect(_choc.bind(r), CONNECT_ONE_SHOT); _debris.append(r); return r

func _choc(_c: Node, r: RigidBody3D) -> void: bruit(str(r.get_meta("matiere")), r.global_position, clampf(r.mass * 0.12 - 9.0, -12.0, 0.0))

func _retirer_debris(r: RigidBody3D) -> void:
	if not is_instance_valid(r): return
	r.freeze = true; r.collision_layer = 0; var w := r.create_tween(); w.tween_property(r, "global_position:y", r.global_position.y - 0.35, 0.8); w.tween_callback(r.queue_free)

func bruit(matiere: String, p: Vector3, db := 0.0) -> void:
	var k: String = SON_DE.get(matiere, matiere); var t := Time.get_ticks_msec()
	if t - int(_son_t.get(k, -999)) < 45: return
	_son_t[k] = t
	if k == "verre": FeuAuSol.bruit(self, "verre", p, db, randf_range(0.95, 1.2)); return
	var s: Array = SONS.get(k, SONS["pierre"]); SonsJoueur.en_place(self, s[0], p, s[1] + db, s[2] * randf_range(0.9, 1.1), 55.0)

## Fabriquer un morceau coûte du temps : au plus quelques-uns par image, et pas plus de 110 en attente (le reste part en poussière).
var _attente: Array[Callable] = []; var _faits := 0
func differer(f: Callable) -> void:
	if _restaure: return
	if _faits < 3: _faits += 1; f.call()
	elif _attente.size() < 110: _attente.append(f)
	elif randf() < 0.5: _attente[randi() % 110] = f

# ------------------------------------------------------------------ événements
## À appeler à chaque morceau qui cède (point du monde) : poussière, son, bruit entendu, chemins refaits, objets posés qui retombent.
func rompu(p: Vector3, matiere: String, ampleur := 1.0) -> void:
	casses += 1
	if _restaure: return
	var c: Color = {"bois": Color(0.42, 0.33, 0.23), "tuile": Color(0.42, 0.27, 0.2), "metal": Color(0.3, 0.27, 0.25), "verre": Color(0.7, 0.75, 0.75), "sable": Color(0.55, 0.46, 0.33), "terre": Color(0.23, 0.17, 0.11)}.get(matiere, Color(0.55, 0.52, 0.47))
	effets._lance("poussiere", p, Vector3.UP, Color(c, 0.6), 1.0)
	if ampleur > 1.5: effets._lance("nuage", p, Vector3.UP, Color(c, 0.4), 0.7)
	if matiere == "metal": effets._lance("etincelles", p, Vector3.UP, Color(1.0, 0.75, 0.4), 0.8)
	bruit(matiere, p, 2.0 * (ampleur - 1.0)); get_tree().call_group("infectes", "entendre", p, 22.0 * maxf(1.0, ampleur * 0.7)); _ruptures.append(p); _noter_nav(p)

func effondrement(p: Vector3, n: int) -> void:
	if _restaure: return
	effets._lance("nuage", p, Vector3.UP, Color(0.55, 0.52, 0.47, 0.5), 1.0); effets._lance("nuage", p + Vector3.DOWN * 1.2, Vector3.UP, Color(0.55, 0.52, 0.47, 0.45), 1.0); bruit("pierre", p, 5.0); SonsJoueur.en_place(self, "barricade/Break", p, 3.0, 0.5, 90.0)
	for g: String in ["infectes", "joueur"]:
		for x: Node in get_tree().get_nodes_in_group(g):
			var y := x as Node3D; if y == null or not y.has_method("toucher"): continue
			var q := y.global_position - p
			if Vector2(q.x, q.z).length() < 1.6 and q.y < 0.5: y.call("toucher", minf(60.0, n * 6.0) * (0.4 if g == "joueur" else 1.0), y.global_position + Vector3.UP * 1.5, Vector3.DOWN, "", 4.0)

## Explosion : tout ce qui est cassable dans le rayon encaisse selon la distance.
func souffle(p: Vector3, rayon: float, force: float) -> void:
	for n: Node in parts.duplicate():
		if is_instance_valid(n) and n.has_method("souffle"):
			if n is CasseMur: n.souffle((n.get_parent() as Node3D).global_transform.affine_inverse() * p, rayon, force)
			else: n.call("souffle", p, rayon, force)
	for r in _debris:
		if not is_instance_valid(r): continue
		var v := r.global_position - p; var l := v.length()
		if l < rayon * 1.6: r.sleeping = false; r.apply_central_impulse((v.normalized() + Vector3.UP * 0.5) * minf(r.mass, 60.0) * 7.0 * (1.0 - l / (rayon * 1.6)))

## Flammes : seules les matières qui brûlent souffrent (appelé à chaque coup de chaleur).
func bruler(p: Vector3, rayon: float, degats: float) -> void:
	for n: Node in parts.duplicate(): if is_instance_valid(n) and n.has_method("bruler"): n.call("bruler", p, rayon, degats)

func reveiller(n: Node) -> void: if not n in _eveil: _eveil.append(n)
func _noter_nav(p: Vector3) -> void:
	_t_nav = 1.2
	for q in _nav: if q.distance_to(p) < 3.0: return
	_nav.append(p)

func _process(dt: float) -> void:
	var t0 := Time.get_ticks_usec(); _faits = 0
	while not _attente.is_empty() and Time.get_ticks_usec() - t0 < 1800: _attente.pop_front().call()
	while not _eveil.is_empty() and Time.get_ticks_usec() - t0 < 3500:
		if not is_instance_valid(_eveil[0]) or _eveil[0].travailler(t0, 3500): _eveil.pop_front()
	if _t_nav > 0.0:
		_t_nav -= dt
		if _t_nav <= 0.0: get_tree().call_group("navigation", "refaire", _nav.duplicate()); _nav.clear()
	_t_objets += dt
	if _t_objets > 0.25: _t_objets = 0.0; _faire_tomber()

## Objets de mission posés sur quelque chose qui vient de céder : ils descendent jusqu'au prochain appui.
func _faire_tomber() -> void:
	if _ruptures.is_empty(): return
	var l := _ruptures.duplicate(); _ruptures.clear()
	for o: Node in get_tree().get_nodes_in_group("poses"):
		var n := o as Node3D; if n == null or not l.any(func(p: Vector3) -> bool: return Vector2(p.x - n.global_position.x, p.z - n.global_position.z).length() < 2.2 and p.y < n.global_position.y + 0.6): continue
		var q := PhysicsRayQueryParameters3D.create(n.global_position + Vector3.UP * 0.25, n.global_position + Vector3.DOWN * 12.0, 1); var h := get_world_3d().direct_space_state.intersect_ray(q)
		if h.is_empty() or n.global_position.y - h.position.y < 0.08: continue
		n.create_tween().tween_property(n, "global_position:y", h.position.y, sqrt(2.0 * (n.global_position.y - h.position.y) / 9.8)).set_ease(Tween.EASE_IN).set_trans(Tween.TRANS_QUAD)

# ------------------------------------------------------------------ sauvegarde
func etat() -> Dictionary:
	var d := {}
	for i in parts.size():
		if not is_instance_valid(parts[i]) or not parts[i].has_method("etat_casse"): continue
		var e: Variant = parts[i].call("etat_casse"); if e: d[str(parts[i].get_meta("cle", "p%d" % i))] = e
	return d

func restaurer(d: Dictionary) -> void:
	_restaure = true
	for i in parts.size():
		var c := str(parts[i].get_meta("cle", "p%d" % i)) if is_instance_valid(parts[i]) else ""
		if d.has(c): parts[i].call("restaurer", d[c])
	_restaure = false
