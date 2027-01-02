extends Node3D
## Assemble le monde, le joueur et les infectés. Options après « -- » :
## -photo=sortie.png -images=N : capture brute ; -vers=x,z,cap : place le joueur ; -sans-infectes ; -sans-titre ; -bilan : mesures puis fermeture.

var monde: Node3D
var joueur: Node3D
var meute: Node
var _args: Dictionary = {}

func _ready() -> void:
	for a: String in OS.get_cmdline_user_args():
		var p := a.trim_prefix("-").split("=", true, 1)
		_args[p[0]] = p[1] if p.size() > 1 else ""
	_bus_audio()
	var ecran := _ecran()
	await get_tree().process_frame
	await get_tree().process_frame
	var t := Time.get_ticks_msec()
	monde = _piece("res://monde/monde.tscn")
	if monde:
		var fini := [false]
		if monde.has_signal("pret"):
			monde.connect("pret", func() -> void: fini[0] = true, CONNECT_ONE_SHOT)
		else:
			fini[0] = true
		monde.add_to_group("monde")
		add_child(monde)
		while not fini[0]:
			await get_tree().process_frame
	print("BH monde pret en ", Time.get_ticks_msec() - t, " ms")
	if monde and monde.has_method("lieu"):
		FutExplosif.armer(monde)
		Casse.armer(monde)
		FutExplosif.Effets.prechauffer(monde)   # évite l'à-coup de la première flamme
	joueur = _piece("res://joueur/joueur.tscn")
	if joueur:
		var d: Transform3D = monde.call("depart") if monde and monde.has_method("depart") else Transform3D(Basis(), Vector3(0, 2, 0))
		if _args.has("vers"):
			var v: PackedStringArray = str(_args["vers"]).split(",")
			var x := float(v[0])
			var z := float(v[1])
			d = Transform3D(Basis(Vector3.UP, deg_to_rad(float(v[2]) if v.size() > 2 else 0.0)), Vector3(x, float(monde.call("hauteur", x, z)) + 0.1, z))
		joueur.transform = d
		add_child(joueur)
		if _args.has("photo") or _args.has("bilan") or _args.has("sans-mission"):
			pass
		elif monde and monde.has_method("lieu") and "actif" in joueur:
			joueur.set("actif", false)
	# en partie normale, la meute n'arrive qu'après le titre et l'intro
	var partie := joueur != null and monde != null and monde.has_method("lieu") and not (_args.has("photo") or _args.has("bilan") or _args.has("sans-mission"))
	if not partie:
		_lacher_meute()
	for i in 3:
		await get_tree().physics_frame
	var fondu := create_tween().set_pause_mode(Tween.TWEEN_PAUSE_PROCESS)
	fondu.tween_property(ecran.get_child(0), "modulate:a", 0.0, 0.8)
	fondu.tween_callback(ecran.queue_free)
	if partie:
		_mission()
	if _args.has("photo") or _args.has("bilan"):
		_controle(ecran)

static var _intro_vue: bool = false

func _mission() -> void:
	var reprise: Dictionary = {}
	if not _intro_vue:
		_intro_vue = true
		if joueur and not _args.has("sans-titre"):
			var titre := EcranTitre.new()
			add_child(titre)
			titre.lancer(monde, joueur)
			if await titre.jouer:
				reprise = Sauvegarde.lire()
		if reprise.is_empty():
			var intro := Cinematique.new()
			add_child(intro)
			intro.lancer(monde, joueur, ScenesHistoire.FILMS["intro"], ScenesHistoire.OUVERTURE)
			await intro.finie
	# le bouton qui passe l'intro ne doit pas faire sauter le joueur
	while Input.is_action_pressed("sauter") or Input.is_action_pressed("interagir"):
		await get_tree().process_frame
	await get_tree().physics_frame
	if not reprise.is_empty() and joueur.has_method("restaurer"):
		joueur.call("restaurer", reprise.get("joueur", {}))
	if Casse.moi and reprise.get("casse") is Dictionary:
		Casse.moi.restaurer(reprise["casse"])
	_lacher_meute()
	var fl := Fluidite.new()
	fl.name = "Fluidite"
	fl.joueur = joueur
	add_child(fl)
	if "actif" in joueur:
		joueur.set("actif", true)
	var m := Mission.new()
	m.name = "Mission"
	add_child(m)
	m.lancer(monde, joueur, meute, reprise.get("mission", {}))

func _lacher_meute() -> void:
	if monde == null or _args.has("sans-infectes") or not ResourceLoader.exists("res://infectes/meute.gd"):
		return
	meute = (load("res://infectes/meute.gd") as GDScript).new()
	meute.name = "Meute"
	add_child(meute)

func _piece(chemin: String) -> Node3D:
	if not ResourceLoader.exists(chemin):
		push_warning("Partie absente : " + chemin)
		return null
	return (load(chemin) as PackedScene).instantiate() as Node3D

## Trois bus réglables dans le menu : la musique, les voix, et tout le reste.
func _bus_audio() -> void:
	for n: String in ["Son", "Musique", "Voix"]:
		if AudioServer.get_bus_index(n) < 0:
			AudioServer.add_bus()
			AudioServer.set_bus_name(AudioServer.bus_count - 1, n)
	# la musique s'efface un peu sous les voix
	var m := AudioServer.get_bus_index("Musique")
	if AudioServer.get_bus_effect_count(m) == 0:
		var c := AudioEffectCompressor.new()
		c.sidechain = &"Voix"
		c.threshold = -32.0
		c.ratio = 3.0
		c.attack_us = 2000.0
		c.release_ms = 600.0
		AudioServer.add_bus_effect(m, c)
	get_tree().node_added.connect(_ranger_son)
	Voix.installer(self)

func _ranger_son(n: Node) -> void:
	if (n is AudioStreamPlayer or n is AudioStreamPlayer3D) and n.get("bus") == &"Master":
		var s: AudioStream = n.get("stream")
		n.set("bus", &"Musique" if s and ("/music/" in s.resource_path or "/histoire/theme_" in s.resource_path) else &"Son")

func _ecran() -> CanvasLayer:
	var c := CanvasLayer.new()
	c.layer = 100
	var fond := ColorRect.new()
	fond.color = Color(0.02, 0.025, 0.025)
	fond.set_anchors_preset(Control.PRESET_FULL_RECT)
	c.add_child(fond)
	var boite := VBoxContainer.new()
	boite.set_anchors_preset(Control.PRESET_CENTER)
	boite.grow_horizontal = Control.GROW_DIRECTION_BOTH
	boite.grow_vertical = Control.GROW_DIRECTION_BOTH
	fond.add_child(boite)
	for l: Array in [["BLIGHTED HORIZON", 54, Color(0.86, 0.83, 0.76)], ["Chargement de l'île…", 20, Color(0.55, 0.55, 0.5)]]:
		var e := Label.new()
		e.text = l[0]
		e.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
		e.add_theme_font_size_override("font_size", l[1])
		e.add_theme_color_override("font_color", l[2])
		boite.add_child(e)
	add_child(c)
	return c

func _controle(ecran: CanvasLayer) -> void:
	if is_instance_valid(ecran):
		ecran.visible = false
	for i in int(str(_args.get("images", "12"))):
		await get_tree().process_frame
	await RenderingServer.frame_post_draw
	print("BH triangles=", RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_TOTAL_PRIMITIVES_IN_FRAME), " appels=", RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_TOTAL_DRAW_CALLS_IN_FRAME), " memoire_video_Mo=", RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_VIDEO_MEM_USED) / 1048576, " infectes=", get_tree().get_nodes_in_group("infectes").size())
	if str(_args.get("photo", "")) != "":
		get_viewport().get_texture().get_image().save_png(str(_args["photo"]))
	get_tree().quit()
