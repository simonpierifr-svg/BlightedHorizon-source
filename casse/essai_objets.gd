extends SceneTree
## Essai sans image : chaque modèle posé se casse, arbres, fûts, sauvegarde.
var bon := 0; var tout := 0
func v(n: String, c: bool, d: Variant = "") -> void: tout += 1; bon += int(c); print("BH_OBJ ", "OK   " if c else "RATE ", n, " ", d)
func t(s: float) -> void: for i in int(s * 60.0): await physics_frame
func _initialize() -> void: _faire()
func _faire() -> void:
	load("res://main.gd").set("_intro_vue", true); change_scene_to_file("res://main.tscn")
	while current_scene == null or not current_scene.has_node("Mission"): await process_frame
	await t(0.3); var c := Casse.moi; var vus := {}; var obj := c.parts.filter(func(x: Node) -> bool: return x is CasseObjet); v("objets armés", obj.size() > 40, obj.size())
	for o: CasseObjet in obj:
		var nom: String = str(o.get_meta("cle")).split(":")[1]; if vus.has(nom) or o.fini: continue
		var n := 0; var i := 0; var p: Vector3 = o.global_transform * (o.lot.centres[i] as Vector3); var n0 := c.casses; var pire := 0
		while c.casses == n0 and n < 400: o.toucher(34.0, p, Vector3.FORWARD, "", 9.0); n += 1; var z := Time.get_ticks_usec(); c._process(0.0); pire = maxi(pire, Time.get_ticks_usec() - z)
		vus[nom] = n; v(nom, n < 400, [n, "balles ; ms", pire / 1000.0, "reste", o.pv.size() - o.ouvert if o.regle.gros else 0]); await physics_frame
	v("résistances différentes", vus.values().min() * 8 < vus.values().max(), [vus.values().min(), vus.values().max()])
	var a: CasseArbres = c.parts.filter(func(x: Node) -> bool: return x is CasseArbres)[0]; var camp: Vector3 = c.monde.lieu("camp").origin; var l := a._autour(camp, 30.0); v("arbres autour du camp", l.size() > 10, l.size())
	l.sort_custom(func(x: Array, y: Array) -> bool: return x[3] < y[3]); var ar: Array = l[0]; var o3 := a._t(ar[0], ar[1], ar[2]).origin; var e := root.get_world_3d().direct_space_state; var D := Vector3(1, 0, 0)
	var r := PhysicsRayQueryParameters3D.create(o3 + Vector3(-2, 1, 0), o3 + Vector3(2, 1, 0), 1); var h := e.intersect_ray(r); v("la balle touche le tronc", not h.is_empty() and h.collider.has_method("toucher"), h.get("collider")); var nb := 0
	while not a.tombes.has([ar[0], ar[1], ar[2]]) and nb < 90: h.collider.toucher(34.0, h.position, D, "", 9.0); nb += 1
	v("l'arbre tombe", nb > 5 and nb < 60, [nb, "balles, essence", c.monde.find_children("*", "", true, false).filter(func(x: Node) -> bool: return "refs" in x)[0].ARBRES[ar[1]]]); await t(5.0)
	var h2 := e.intersect_ray(PhysicsRayQueryParameters3D.create(o3 + Vector3(-1, 2.2, 0.0), o3 + Vector3(0.6, 2.2, 0), 1)); v("plus de tronc debout", h2.is_empty() or not h2.collider is CasseArbres.Tronc)
	var f := get_nodes_in_group("futs"); var n1 := c.casses; f[0].toucher(200.0, f[0].global_position, D); await t(2.0); v("un fût casse autour de lui", c.casses > n1, c.casses - n1)
	var s := JSON.stringify(c.etat()); print("BH_OBJ sauvegarde ", s.length()); change_scene_to_file("res://main.tscn"); await process_frame; await process_frame
	while current_scene == null or not current_scene.has_node("Mission"): await process_frame
	c = Casse.moi; var d0: Dictionary = JSON.parse_string(s); c.restaurer(d0); await t(0.5); v("même état après reprise", JSON.parse_string(JSON.stringify(c.etat())) == d0)
	print("BH_OBJ BILAN ", bon, " / ", tout); quit()
