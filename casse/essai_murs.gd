extends SceneTree
## Essai sans image : murs, appuis, bois, tuiles, fenêtres, sauvegarde.
var bon := 0; var tout := 0
func v(n: String, c: bool, d: Variant = "") -> void: tout += 1; bon += int(c); print("BH_CASSE ", "OK   " if c else "RATE ", n, " ", d)
func t(s: float) -> void: for i in int(s * 60.0): await physics_frame
func _initialize() -> void: _faire()
func ray(a: Vector3, b: Vector3, m := 513) -> Dictionary: return root.get_world_3d().direct_space_state.intersect_ray(PhysicsRayQueryParameters3D.create(a, b, m))
func _faire() -> void:
	load("res://main.gd").set("_intro_vue", true); change_scene_to_file("res://main.tscn")
	while current_scene == null or not current_scene.has_node("Mission"): await process_frame
	await t(0.5); var c := Casse.moi; v("armée", c != null); var murs := c.parts.filter(func(x: Node) -> bool: return x is CasseMur); var st: CasseStructure = c.parts.filter(func(x: Node) -> bool: return x is CasseStructure)[0]; var kits := c.parts.filter(func(x: Node) -> bool: return x is CasseFenetre)
	v("murs", murs.size() == 6, murs.map(func(m: CasseMur) -> Array: return [m.nc, m.nr, m.get_shape_owners().size()])); v("pièces", st.pieces.size() > 400, [st.pieces.size(), st.pieces.filter(func(p: CasseStructure.Piece) -> bool: return p.libre).size(), kits.size()])
	for m: CasseMur in murs: m._ecrouler()
	st._sale = true; st.travailler(0, 0); v("rien ne tombe tout seul", c.casses == 0 and st.cassees.is_empty(), [c.casses, st.cassees.size()])
	var g: Transform3D = (murs[0].get_parent() as Node3D).global_transform; var A := g * Vector3(1.4, 1.6, 7.0); var B := g * Vector3(1.4, 1.6, 2.0); var dir := (B - A).normalized()
	var coups := 0; var h := ray(A, B); v("le mur arrête la balle", not h.is_empty() and h.collider is CasseMur, h.get("collider")); var tp := 0; var pire := 0
	while not h.is_empty() and h.collider is CasseMur and coups < 80:
		tp = Time.get_ticks_usec(); h.collider.toucher(34.0, h.position, dir, "", 9.0); coups += 1; pire = maxi(pire, Time.get_ticks_usec() - tp); tp = Time.get_ticks_usec(); c._process(0.0); pire = maxi(pire, Time.get_ticks_usec() - tp); while not c._eveil.is_empty(): await process_frame
		await physics_frame; h = ray(A, B)
	v("le mur se perce au fusil", coups > 4 and coups < 40, [coups, "balles ; pire zone µs", pire]); await t(1.0); v("des pierres au sol", c._debris.size() >= 2, c._debris.size())
	# bois du plancher de l'étage
	var P := g * Vector3(-2.0, 1.5, 0.5); var n := 0; h = ray(P, P + Vector3.UP * 2.0)
	while not h.is_empty() and n < 120: h.collider.toucher(34.0, h.position, Vector3.UP, "", 9.0); n += 1; await physics_frame; h = ray(P, P + Vector3.UP * 2.0)
	v("le plancher se perce", n > 1 and n < 60, [n, st.cassees.size()])
	var verre: CasseFenetre = null
	for k: CasseFenetre in kits: if k.genre == "verre": verre = k
	if verre: verre.toucher(15.0, verre.global_position, Vector3.FORWARD); v("une vitre : un plomb", not verre.vive)
	# explosion contre la façade
	var nb: int = murs[0].retirees; var tt := Time.get_ticks_usec(); c.souffle(g * Vector3(-1.9, 0.7, 4.8), 6.0, 900.0); var ms := (Time.get_ticks_usec() - tt) / 1000.0; var im := 0.0
	for i in 90: var z := Time.get_ticks_usec(); await process_frame; im = maxf(im, (Time.get_ticks_usec() - z) / 1000.0)
	await t(3.0); v("l'explosion ouvre la façade", murs[0].retirees - nb > 10, [murs[0].retirees - nb, "pierres ; ms", ms, "pire image ms", im]); v("on passe par le trou", ray(g * Vector3(-1.9, 0.9, 6.0), g * Vector3(-1.9, 0.9, 3.0), 1).is_empty())
	var e := JSON.stringify(c.etat()); var avant := murs.map(func(m: CasseMur) -> int: return m.retirees); print("BH_CASSE sauvegarde ", e.length(), " octets, cassées ", st.cassees.size(), " débris ", c._debris.size())
	# tout le mur sud miné : ce qu'il porte s'écroule
	var s0 := st.cassees.size()
	for i in 14: c.souffle(g * Vector3(-4.6 + i * 0.7, 0.5, 4.3), 3.0, 1500.0); await t(0.1)
	await t(3.0); v("sans mur, le haut s'écroule", murs[0].retirees > 300 and st.cassees.size() > s0 + 20, [murs[0].retirees, st.cassees.size()])
	change_scene_to_file("res://main.tscn"); await process_frame; await process_frame
	while current_scene == null or not current_scene.has_node("Mission"): await process_frame
	c = Casse.moi; c.restaurer(JSON.parse_string(e)); await t(1.0); v("état rendu à l'identique", c.parts.filter(func(x: Node) -> bool: return x is CasseMur).map(func(m: CasseMur) -> int: return m.retirees) == avant, avant); v("sans débris", c._debris.is_empty())
	print("BH_CASSE BILAN ", bon, " / ", tout); quit()
