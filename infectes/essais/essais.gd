extends SceneTree
## Essais automatiques : ../godot --headless --path . --fixed-fps 30 -s infectes/essais/essais.gd [-- nom1,nom2]
const Etat := {ERRER = 0, ECOUTER = 1, CHERCHER = 2, POURSUIVRE = 3, ATTAQUER = 4, TITUBER = 5, CHUTE = 6, MORT = 7}
var monde: Node3D
var j: CharacterBody3D
var bilan: Array = []
var scene: Node3D

func _init() -> void: _tout.call_deferred()

func _tout() -> void:
	scene = Node3D.new(); root.add_child(scene); current_scene = scene
	monde = load("res://infectes/essais/faux_monde.gd").new(); scene.add_child(monde)
	j = load("res://infectes/essais/faux_joueur.gd").new(); scene.add_child(j)
	load("res://infectes/infecte.gd").precharger(); await images(3)
	var a := OS.get_cmdline_user_args(); var noms: PackedStringArray = a[0].split(",") if a.size() else PackedStringArray(["taille", "errance", "glisse", "vue", "bruit", "poursuite", "mur_local", "attaque", "zones", "jambe", "corps", "nav", "vague", "cout"])
	for n in noms:
		print("--- ", n); vider(); j.va = Vector3.ZERO; j.sante = 100.0; j.coups = 0; j.accroupi = false; placer_joueur(0, 0)
		await images(3); await call("essai_" + n)
	print("=== BILAN"); var ok := 0
	for b: Array in bilan: print(("OK    " if b[1] else "ÉCHEC ") + b[0]); ok += 1 if b[1] else 0
	print("%d / %d" % [ok, bilan.size()]); quit(0 if ok == bilan.size() else 1)

func note(n: String, ok: bool) -> void: bilan.append([n, ok]); print("  ", "ok " if ok else "ÉCHEC ", n)
func images(n: int) -> void: for i in n: await physics_frame
func secondes(s: float) -> void: await images(int(s * Engine.physics_ticks_per_second))
func placer_joueur(x: float, z: float) -> void: j.global_position = Vector3(x, monde.hauteur(x, z) + 0.05, z); j.velocity = Vector3.ZERO
func vider() -> void: for i in get_nodes_in_group("essai"): i.remove_from_group("infectes"); i.free()
func creer(x: float, z: float, cap_deg := 0.0, g := 5, ia := true, mod := "Rodeur") -> Node3D:
	var i: Node3D = load("res://infectes/infecte.tscn").instantiate(); i.modele = mod; i.graine = g; i.ia = ia; i.monde = monde; i.joueur = j
	i.position = Vector3(x, monde.hauteur(x, z) + 0.03, z); i.rotation.y = deg_to_rad(cap_deg); i.add_to_group("essai"); scene.add_child(i); return i

func essai_taille() -> void:
	for m: String in ["Rodeur", "Femme", "Hazmat", "Ouvrier", "Soldat", "Ecorche"]:
		var i := creer(3, 3, 0, 2, false, m); await images(20)
		var t: Vector3 = i.squelette.get_bone_global_pose(i.squelette.find_bone("Head")).origin; var p: Vector3 = i.squelette.get_bone_global_pose(i.squelette.find_bone("LeftToeBase_05")).origin; var ch: Vector3 = i.squelette.get_bone_global_pose(i.squelette.find_bone("LeftFoot_04")).origin
		var bb: AABB = i.maillage.mesh.surface_get_arrays(0)[0].size() > 0 and true if false else AABB()
		var v: PackedVector3Array = i.maillage.mesh.surface_get_arrays(0)[0]; bb = AABB(v[0], Vector3.ZERO)
		for q in v: bb = bb.expand(q)
		note("%s : %.2f m debout, face à -Z, orteils à %.3f m" % [m, bb.size.y, p.y], bb.size.y > 1.75 and bb.size.y < 1.9 and p.z < ch.z and absf(p.y) < 0.05 and t.y > 1.3 and i.squelette.global_basis.get_scale().is_equal_approx(Vector3.ONE))
		i.free()

func essai_errance() -> void:
	placer_joueur(-90, 90); var l: Array = []
	for k in 5: l.append(creer(5 + k * 3, 6, k * 70, 10 + k))
	var dep := l.map(func(i: Node3D) -> Vector3: return i.global_position); var chemin := [0.0, 0.0, 0.0, 0.0, 0.0]; var pr := dep.duplicate(); var phases := {}
	for t in 60 * 40:
		await physics_frame
		for k in 5: chemin[k] += l[k].global_position.distance_to(pr[k]); pr[k] = l[k].global_position
	for i in l: phases[snappedf(i._phase + float(i.arbre["parameters/repos_v/scale"]), 0.0001)] = true
	var sous := l.filter(func(i: Node3D) -> bool: return i.global_position.y < monde.hauteur(i.global_position.x, i.global_position.z) - 0.1).size()
	note("errance : distances en 40 s %s" % str(chemin.map(func(x: float) -> float: return snappedf(x, 0.1))), chemin.min() > 1.0 and chemin.max() < 45.0 and sous == 0)
	note("cycles tous différents", phases.size() == 5)

func essai_glisse() -> void:
	# vitesse au sol du point d'appui dans la pose affichée (après correction des pieds), joueur proche
	for v: float in [0.8, 3.4]:
		placer_joueur(-8, 14); var i := creer(-14, 14, -90, 5, false); i._v_voulue = v; await secondes(1.5); var r := {}; var pr := {}; var somme := 0.0; var n := 0; var p0 := i.global_position
		i.squelette.skeleton_updated.connect(func() -> void: for os: String in ["LeftToeBase_05", "RightToeBase_09", "LeftFootHeel_00", "RightFootHeel_010"]: r[os] = i.squelette.global_transform * i.squelette.get_bone_global_pose(i.squelette.find_bone(os)).origin)
		for t in 120:
			placer_joueur(i.global_position.x + 5, i.global_position.z); await process_frame; await physics_frame
			var m := 1e9; var d := 0.0
			for os: String in r:
				var p: Vector3 = r[os]; var h: float = p.y - monde.hauteur(p.x, p.z)
				if pr.has(os) and h < m: m = h; d = Vector2(p.x - pr[os].x, p.z - pr[os].z).length()
				pr[os] = p
			if m < 0.03: somme += d; n += 1
		var g := somme / maxf(n, 1) * 60.0; var vm := p0.distance_to(i.global_position) / 2.0
		note("glissement du pied d'appui à %.2f m/s réels : %.2f m/s" % [vm, g], n > 20 and g < vm * 0.1 + 0.05 and vm > v * 0.8); i.free()

func essai_vue() -> void:
	placer_joueur(0, 0)
	var devant := creer(0, 14, 0, 5); await secondes(3.0)
	note("vu de face à 14 m : %s" % devant.nom_etat(), devant.etat in [Etat.POURSUIVRE, Etat.ATTAQUER]); vider()
	var dos := creer(6, 14, 180, 5); dos._duree = 99.0; await secondes(3.0)
	note("de dos, ne voit rien : %s" % dos.nom_etat(), dos.etat == Etat.ERRER); vider()
	placer_joueur(0, -14); var mur := creer(0, -26, 180, 5); mur._duree = 99.0; await secondes(3.0)
	note("joueur caché par le mur : %s" % mur.nom_etat(), mur.etat == Etat.ERRER)

func essai_bruit() -> void:
	placer_joueur(-60, 50); var i := creer(0, 12, 0, 5); i._duree = 99.0; var loin := creer(30, 30, 0, 6); loin._duree = 99.0
	await secondes(0.5); call_group("infectes", "entendre", Vector3(-14, 1.5, 8), 25.0); var vus := {}
	for t in 60 * 12: await physics_frame; vus[i.nom_etat()] = true
	note("bruit : états %s, à %.1f m de la source" % [str(vus.keys()), i.global_position.distance_to(Vector3(-14, 1.5, 8))], vus.has("écouter") and vus.has("chercher") and i.global_position.distance_to(Vector3(-14, 1.5, 8)) < 8.0)
	note("hors du rayon : ne réagit pas", loin.etat == Etat.ERRER)

func essai_poursuite() -> void:
	placer_joueur(-6, 0); var i := creer(-6, 16, 0, 5); var ami := creer(-14, 20, 180, 6); ami._duree = 99.0
	j.va = Vector3(-2.2, 0, -0.5); await secondes(5.0)
	note("poursuit un joueur qui fuit : %.1f m, %s" % [i.global_position.distance_to(j.global_position), i.nom_etat()], i.etat in [Etat.POURSUIVRE, Etat.ATTAQUER] and i.global_position.distance_to(j.global_position) < 12.0)
	note("voisin alerté : %s" % ami.nom_etat(), ami.etat != Etat.ERRER)
	j.va = Vector3.ZERO; placer_joueur(-90, -30); await secondes(14.0)
	note("perd la trace puis cherche : %s" % i.nom_etat(), i.etat in [Etat.CHERCHER, Etat.ERRER, Etat.ECOUTER])

func essai_mur_local() -> void:
	# le U de murs sépare l'infecté du joueur, sans carte de navigation
	placer_joueur(0, -19); var i := creer(0, -12.5, 0, 5); i._vu_a = i._temps; i.perception = 1.0; i._vu_a = 0.0; i._vu_pos = j.global_position; i._changer(Etat.POURSUIVRE)
	var t := 0.0; var dmin := 99.0
	while t < 25.0:
		await physics_frame; t += 1.0 / 60; i._vu_a = i._temps; i._vu_pos = j.global_position; dmin = minf(dmin, i.global_position.distance_to(j.global_position))
		if j.coups > 0: break
	note("sort du U et contourne le mur sans carte : frappe après %.1f s (plus près %.1f m)" % [t, dmin], j.coups > 0)

func essai_attaque() -> void:
	placer_joueur(0, 5); var i := creer(0, 9, 0, 5); var t := 0.0
	while t < 8.0 and j.coups == 0: await physics_frame; t += 1.0 / 60
	note("premier coup après %.1f s, santé %.0f" % [t, j.sante], j.coups > 0 and j.sante < 100.0)
	vider(); j.coups = 0; j.sante = 1000.0
	for k in 5: creer(sin(k * 1.25) * 7, 5 + cos(k * 1.25) * 7, rad_to_deg(k * 1.25), 20 + k)
	await secondes(9.0)
	var angles: Array = []; for n in get_nodes_in_group("essai"): angles.append(int(rad_to_deg(atan2(n.global_position.x - j.global_position.x, n.global_position.z - j.global_position.z))))
	angles.sort(); note("cinq autour du joueur : %d coups, angles %s" % [j.coups, str(angles)], j.coups >= 3)

func tirer(i: Node3D, os: String, degats: float, dir := Vector3(0, 0, 1), force := 8.0) -> void:
	var p: Vector3 = (i.zones[os].get_child(0) as Node3D).global_position
	var r := scene.get_world_3d().direct_space_state.intersect_ray(PhysicsRayQueryParameters3D.create(p - dir * 3.0, p + dir, 4 | 8))
	if r.is_empty(): print("  rayon sans zone ", os); i.toucher(degats, p, dir, os, force); return
	r.collider.toucher(degats, r.position, dir, "", force)

func essai_zones() -> void:
	placer_joueur(-90, 90)
	var pertes := {}
	for os: String in ["Head", "Torso", "LowerArm.L", "LeftLeg_03"]:
		var i := creer(0, 8, 0, 5, false, "Soldat"); await images(8); var s: float = i.sante; tirer(i, os, 20.0); pertes[os] = snappedf(s - i.sante, 0.1); await images(4); i.free()
	note("dégâts pour 20 : %s" % str(pertes), pertes["Head"] == 80.0 and pertes["Torso"] == 20.0 and pertes["LowerArm.L"] < 15.0 and pertes["LeftLeg_03"] < 15.0)
	var i := creer(0, 8, 0, 5, false, "Soldat"); await images(8)
	var t0: Vector3 = i.zones["Head"].global_position; tirer(i, "Torso", 5.0, Vector3(0, 0, 1), 10.0); var m := 0.0
	for k in 20: await process_frame; m = maxf(m, i.zones["Head"].global_position.distance_to(t0))
	note("recul local : tête déplacée de %.0f cm" % (m * 100), m > 0.04 and m < 0.5)
	i.free(); i = creer(0, 8, 0, 5, true, "Soldat"); await images(8); tirer(i, "Torso", 40.0); await images(6); var e: String = i.nom_etat(); await secondes(3.0)
	note("gros impact : %s puis %s" % [e, i.nom_etat()], e == "tituber" and i.etat != Etat.TITUBER)
	i.free(); i = creer(0, 8, 0, 5, true); await images(8); tirer(i, "Head", 30.0); note("une balle de 30 en tête tue le rôdeur", i.etat == Etat.MORT)

func essai_jambe() -> void:
	placer_joueur(0, 0); var i := creer(0, 12, 0, 5, true, "Soldat"); await secondes(1.0)
	tirer(i, "LeftLeg_03", 35.0); await images(5); var e: String = i.nom_etat(); await secondes(2.6); var y: float = i.zones["Torso"].global_position.y - monde.hauteur(i.zones["Torso"].global_position.x, i.zones["Torso"].global_position.z)
	await secondes(5.0); var v := 0.0
	for k in 60: await physics_frame; v = maxf(v, i._v)
	note("jambe : %s, buste à %.2f m, puis debout à %.1f m/s (%s)" % [e, y, v, i.nom_etat()], e == "chute" and y < 0.6 and v < 1.4 and i.etat != Etat.CHUTE)

func essai_corps() -> void:
	placer_joueur(-90, 90); var pire := 99.0; var bas := ""; var etir := 0.0; var tps := []; var endormis := 0; var vf := 0.0; var trembl := 0.0; var total := 0
	var cas := [["Head", 0.0, 0.0, 8.0], ["Torso", 0.0, 3.4, 12.0], ["Torso", 20.0, 0.0, 25.0], ["LeftUpLeg_02", 24.0, 0.8, 6.0], ["Hips", -8.0, 3.4, 40.0], ["UpperArm.R", 30.0, 0.8, 10.0]]
	for c: Array in cas:
		for g in 2:
			total += 1; var i := creer(c[1], 10 + g * 4, g * 130, 30 + g, false); i._v_voulue = c[2]; await secondes(1.6)
			var dir := Vector3(sin(g * 2.0), 0, cos(g * 2.0)); tirer(i, c[0], 500.0, dir, c[3]); var t := 0.0; var dern := -1.0; var prec := {}; var rendu := {}
			i.squelette.skeleton_updated.connect(func() -> void: for o: String in ["Head", "Hips", "LeftHand_037", "RightFoot_08", "Fist.R"]: rendu[o] = i.squelette.global_transform * i.squelette.get_bone_global_pose(i.squelette.find_bone(o)).origin)
			while t < 10.0:
				await physics_frame; t += 1.0 / 60
				for os: String in i.zones:
					var z: Node3D = i.zones[os]; var p: Vector3 = (z.get_child(0) as Node3D).global_position; 
					if t > 1.0 and p.y - 0.001 - monde.hauteur(p.x, p.z) < pire: pire = p.y - monde.hauteur(p.x, p.z); bas = "%s, cas %s %d, à %.1f s, figé %s" % [os, c[0], g, t, i.corps_fige]
				for o: String in rendu:
					if t > 4.5 and prec.has(o): 
						if rendu[o].distance_to(prec[o]) > maxf(trembl, 0.003): trembl = rendu[o].distance_to(prec[o]); print("   saut ", o, " cas ", c[0], g, " t ", t, " ", trembl)
					prec[o] = rendu[o]
				var sk: Skeleton3D = i.squelette
				for b in [["LeftUpLeg_02", "LeftLeg_03", 0.372], ["LeftLeg_03", "LeftFoot_04", 0.376], ["UpperArm.R", "LowerArm.R", 0.351], ["Neck", "Head", 0.074]]:
					etir = maxf(etir, absf(sk.get_bone_global_pose(sk.find_bone(b[0])).origin.distance_to(sk.get_bone_global_pose(sk.find_bone(b[1])).origin) - b[2]))
				if i.corps_fige and dern < 0: dern = t
			if dern > 0: endormis += 1
			tps.append(snappedf(dern, 0.1)); vf = maxf(vf, i.zones["Torso"].linear_velocity.length()); i.free()
	note("12 chutes : centre d'os le plus bas %.3f m du sol (%s)" % [pire, bas], pire > -0.03)
	note("longueur d'os : écart maximal %.1f mm" % (etir * 1000), etir < 0.003)
	note("endormis %d/%d, après %s s" % [endormis, total, str(tps)], endormis == total)
	note("pose affichée immobile après 4,5 s : %.2f mm par image, vitesse %.3f" % [trembl * 1000, vf], trembl < 0.002)

func essai_nav() -> void:
	placer_joueur(0, -19); var n: Node = load("res://infectes/navigation.gd").new(); scene.add_child(n); n.suivi = j; n.demarrer(monde); var t := 0
	while n.cuites < 25 and t < 60 * 120: await physics_frame; t += 1
	await images(10); var c := NavigationServer3D.map_get_path(scene.get_world_3d().navigation_map, Vector3(0, 1.5, -12.5), Vector3(0, 1.5, -19), true); var l := 0.0
	for k in c.size() - 1: l += c[k].distance_to(c[k + 1])
	note("25 tuiles en %d images, pire image %.2f ms, chemin autour du mur : %d points, %.1f m" % [t, n.pire_us / 1000.0, c.size(), l], n.cuites >= 25 and l > 12.0 and c[c.size() - 1].distance_to(Vector3(0, 1.5, -19)) < 1.5)
	var c2 := NavigationServer3D.map_get_path(scene.get_world_3d().navigation_map, Vector3(-40, monde.hauteur(-40, 20), 20), Vector3(40, monde.hauteur(40, 20), 20), true)
	note("tuiles reliées : arrivée à %.1f m du but" % (c2[c2.size() - 1].distance_to(Vector3(40, monde.hauteur(40, 20), 20)) if c2.size() else 99.0), c2.size() > 1 and c2[c2.size() - 1].distance_to(Vector3(40, monde.hauteur(40, 20), 20)) < 2.0)
	var i := creer(0, -12.5, 0, 5); i.perception = 1.0; i._vu_a = 0.0; i._vu_pos = j.global_position; i._changer(Etat.POURSUIVRE); var s := 0.0
	while s < 20.0 and j.coups == 0: await physics_frame; s += 1.0 / 60; i._vu_a = i._temps; i._vu_pos = j.global_position
	note("contourne le mur avec la carte : frappe après %.1f s" % s, j.coups > 0)
	vider(); n.queue_free(); await images(5)

func essai_vague() -> void:
	placer_joueur(0, 5); j.sante = 100000.0; var cam := Camera3D.new(); scene.add_child(cam); cam.global_position = j.global_position + Vector3.UP * 1.6; cam.current = true
	var m: Node3D = load("res://infectes/meute.gd").new(); m.auto = false; m.monde = monde; scene.add_child(m); m.cuire_navigation(monde); await images(10)
	m.vague(j.global_position, 12); var dmin := 999.0; var dmax := 0.0; var vus := 0; var n := 0; var deja := {}
	for k in 60:
		await physics_frame
		for v: Node3D in m.vivants:
			if deja.has(v): continue
			deja[v] = true; n += 1; var d: float = v.global_position.distance_to(j.global_position); dmin = minf(dmin, d); dmax = maxf(dmax, d); vus += 1 if m._vu(v.global_position, cam) else 0
	note("vague : %d apparus entre %.0f et %.0f m, %d visibles à la naissance" % [n, dmin, dmax, vus], n == 12 and dmin > 43.0 and dmax < 73.0 and vus == 0)
	var t := 0.0; var pres := 0
	while t < 60.0:
		await physics_frame; t += 1.0 / 60; pres = m.vivants.filter(func(v: Node3D) -> bool: return v.global_position.distance_to(j.global_position) < 8.0).size()
		if pres >= 11 and t > 5.0: break
	note("arrivés près du centre : %d/12 en %.0f s, %d coups portés" % [pres, t, j.coups], pres >= 11 and j.coups > 0)
	for v: Node3D in m.vivants.duplicate(): v.toucher(900, v.global_position + Vector3.UP * 1.3, Vector3.FORWARD, "Torso", 10)
	await secondes(1.0); note("tous tués, compteur %d" % m.tues, m.tues == 12 and m.vivants.is_empty()); m.queue_free(); cam.queue_free(); await images(5)

func essai_cout() -> void:
	placer_joueur(0, 5); j.sante = 1e9
	for cas: Array in [["20 qui errent à 10-45 m", 45.0, false], ["20 en poursuite autour du joueur", 25.0, true]]:
		vider(); await images(2); var u := Time.get_ticks_usec()
		for k in 20: var a := k * 2.4; var r: float = 10.0 + k * (cas[1] - 10.0) / 20.0; var i := creer(cos(a) * r, 5 + sin(a) * r, k * 40, 100 + k, true, ["Rodeur", "Femme", "Hazmat", "Ouvrier", "Soldat", "Ecorche"][k % 6]); i.vue_distance = 60.0 if cas[2] else 0.0
		var naiss := (Time.get_ticks_usec() - u) / 20000.0; await secondes(2.0)
		if cas[2]: call_group("infectes", "alerter", j.global_position)
		# temps réel par image : tout le jeu tourne sans affichage, l'écart avec une scène vide est le coût des infectés
		var n := 300; var u0 := Time.get_ticks_usec(); var pire := 0; var av := u0
		for k in n: await physics_frame; var x := Time.get_ticks_usec(); pire = maxi(pire, x - av); av = x
		var ms := (av - u0) / 1000.0 / n
		note("%s : %.2f ms par image (pire %.1f), naissance %.1f ms" % [cas[0], ms, pire / 1000.0, naiss], ms < 5.0)
	vider()
