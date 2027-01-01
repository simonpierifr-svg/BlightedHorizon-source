extends Control
## Sac (12 cases) et fabrication, par-dessus le jeu qui continue. Tout est dessiné ici, dans le style du menu pause.

const CLAIR := Color(0.90, 0.89, 0.85)
const ACCENT := Color(0.74, 0.62, 0.40)
const X0 := 150.0
const Y0 := 306.0
const CASE := 148.0
const PAS := 158.0
const ECART_MUN := 34.0       ## la dernière rangée (munitions) est un peu détachée
const LARGE := 622.0
const DUREE_FAB := 0.9

var joueur: Joueur
var ouvert := false
var onglet := 0
var choix := 0                ## case 0-11
var recette := 0
var arme_fab := 0
var fine: Font
var gras: Font
var icones: Dictionary = {}   ## id -> Texture2D

var _alpha := 0.0
var _t_fab := -1.0
var _rep := 0.0
var _rep_dir := Vector2i.ZERO
var _souris := Vector2.ZERO
var _vp: SubViewport

func _ready() -> void:
	mouse_filter = Control.MOUSE_FILTER_IGNORE; visible = false; modulate.a = 0.0
	if DisplayServer.get_name() != "headless": _rendre_icones()

## Une seule image de 4 x 3 vignettes, rendue une fois à partir des modèles 3D puis découpée.
func _rendre_icones() -> void:
	_vp = SubViewport.new(); _vp.size = Vector2i(1024, 768); _vp.transparent_bg = true; _vp.own_world_3d = true; _vp.msaa_3d = Viewport.MSAA_4X; _vp.use_taa = false; _vp.render_target_update_mode = SubViewport.UPDATE_ALWAYS; add_child(_vp)
	var c := Camera3D.new(); c.projection = Camera3D.PROJECTION_ORTHOGONAL; c.size = 3.0; c.position = Vector3(0, 0, 10); c.near = 0.1; c.far = 30.0; var e := Environment.new(); e.background_mode = Environment.BG_COLOR; e.background_color = Color(0, 0, 0, 0); e.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR; e.ambient_light_color = Color(0.62, 0.66, 0.72); e.ambient_light_energy = 0.75; e.tonemap_mode = Environment.TONE_MAPPER_AGX
	var ciel := Sky.new(); var cm := ProceduralSkyMaterial.new(); cm.sky_top_color = Color(0.75, 0.78, 0.82); cm.sky_horizon_color = Color(0.35, 0.34, 0.33); cm.ground_bottom_color = Color(0.05, 0.05, 0.05); cm.ground_horizon_color = Color(0.25, 0.24, 0.22); ciel.sky_material = cm; e.sky = ciel; e.reflected_light_source = Environment.REFLECTION_SOURCE_SKY; c.environment = e; _vp.add_child(c)
	for l: Array in [[Vector3(-38, -35, 0), 2.3, Color(1.0, 0.95, 0.87)], [Vector3(-15, 130, 0), 1.1, Color(0.75, 0.85, 1.0)]]: var d := DirectionalLight3D.new(); d.rotation_degrees = l[0]; d.light_energy = l[1]; d.light_color = l[2]; _vp.add_child(d)
	var ids := ObjetsJoueur.ids()
	for i in ids.size():
		var r := Node3D.new(); var m := ObjetsJoueur.modele(ids[i]); r.add_child(m); r.rotation_degrees = Vector3(24, -32 if ids[i] != "cartouches_fusil_assaut" else 0, 0); _vp.add_child(r)
		var b := ObjetAuSol.boite(m); m.position -= b.get_center(); var t := r.transform * AABB(-b.size * 0.5, b.size); var k := 0.84 / maxf(t.size.x, t.size.y); r.scale = Vector3.ONE * k; r.position = Vector3(i % 4 - 1.5, 1.0 - i / 4, 0)
	c.make_current()
	for i in 4: await RenderingServer.frame_post_draw
	if not is_inside_tree(): return
	var im := _vp.get_texture().get_image(); im.generate_mipmaps(); var tx := ImageTexture.create_from_image(im)
	for i in ids.size(): var a := AtlasTexture.new(); a.atlas = tx; a.region = Rect2(i % 4 * 256, i / 4 * 256, 256, 256); icones[ids[i]] = a
	_vp.queue_free(); _vp = null; queue_redraw()

func ouvrir() -> void:
	if ouvert: return
	ouvert = true; visible = true; _t_fab = -1.0; _rep_dir = Vector2i.ZERO; arme_fab = joueur.objet if joueur.objet < 3 else arme_fab; _souris = get_local_mouse_position()
	if DisplayServer.get_name() != "headless" and not EntreesJoueur.manette_active: Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
	queue_redraw()

func fermer() -> void:
	if not ouvert: return
	ouvert = false; _t_fab = -1.0
	if DisplayServer.get_name() != "headless" and joueur.actif: Input.mouse_mode = Input.MOUSE_MODE_CAPTURED

## Objet montré par une case : {} ou {"id", "n"}
func contenu(i: int) -> Dictionary:
	if i < ObjetsJoueur.CASES: return joueur.sac.cases[i]
	var k := i - ObjetsJoueur.CASES
	return {"id": ObjetsJoueur.MUNITIONS[k], "n": joueur.reserves[k]} if joueur.reserves[k] > 0 else {}

func _process(dt: float) -> void:
	_alpha = move_toward(_alpha, 1.0 if ouvert else 0.0, dt * 9.0); modulate.a = _alpha; visible = _alpha > 0.0
	if not ouvert or get_tree().paused: return
	queue_redraw()
	if _t_fab >= 0.0:
		_t_fab += dt
		if _t_fab >= DUREE_FAB: _t_fab = -1.0; _fabrique()
	if Input.is_action_just_pressed("sac_fermer"): fermer(); joueur.sac_ferme(); return
	if Input.is_action_just_pressed("sac_onglet_g"): _onglet(0)
	elif Input.is_action_just_pressed("sac_onglet_d"): _onglet(1)
	var d := Vector2i(int(Input.is_action_pressed("sac_droite")) - int(Input.is_action_pressed("sac_gauche")), int(Input.is_action_pressed("sac_bas")) - int(Input.is_action_pressed("sac_haut")))
	if d != _rep_dir: _rep_dir = d; _rep = 0.34; if d != Vector2i.ZERO: bouger(d)
	elif d != Vector2i.ZERO: _rep -= dt; if _rep <= 0.0: _rep = 0.13; bouger(d)
	_pointer()
	if not ouvert: return
	if Input.is_action_just_pressed("sac_utiliser"): valider()
	elif Input.is_action_just_pressed("sac_jeter") and onglet == 0: jeter()

func _onglet(o: int) -> void:
	if o != onglet: onglet = o; _t_fab = -1.0; joueur._joue("Weapons/Swing", -24.0, 1.3)

func bouger(d: Vector2i) -> void:
	_t_fab = -1.0
	if onglet == 0: choix = posmod(choix % 4 + d.x, 4) + posmod(choix / 4 + d.y, 3) * 4
	else:
		recette = posmod(recette + d.y, ObjetsJoueur.RECETTES.size())
		if d.x != 0 and ObjetsJoueur.RECETTES[recette].id == "cartouches": arme_fab = posmod(arme_fab + d.x, 3)

func valider() -> void:
	if onglet == 0:
		var c := contenu(choix); if not c.is_empty(): joueur.utiliser(c.id)
	elif _t_fab < 0.0:
		if joueur.sac.possible(ObjetsJoueur.RECETTES[recette]): _t_fab = 0.0; joueur._joue("loot/Search", -10.0)
		else: joueur.message("Il manque des matériaux", 1.6); joueur._joue("Weapons/Empty", -16.0, 0.8)

func _fabrique() -> void:
	var r: Dictionary = ObjetsJoueur.RECETTES[recette]; var e := joueur.sac.fabriquer(r, arme_fab)
	if e != "": joueur.message(e, 1.8)
	else: joueur._joue("ui/Pickup", -9.0); joueur.vibrer(0.2, 0.0, 0.05)

func jeter() -> void:
	var c := contenu(choix); if not c.is_empty(): joueur.jeter(c.id, choix)

func _rect(i: int) -> Rect2: return Rect2(X0 + i % 4 * PAS, Y0 + i / 4 * PAS + (ECART_MUN if i >= 8 else 0.0), CASE, CASE)
func _rect_r(i: int) -> Rect2: return Rect2(X0, Y0 + i * 122.0, LARGE, 114.0)

func _pointer() -> void:
	if EntreesJoueur.manette_active: return
	var p := get_local_mouse_position(); var bouge := p.distance_to(_souris) > 1.5; _souris = p; var sur := -1
	for i in (12 if onglet == 0 else ObjetsJoueur.RECETTES.size()): if (_rect(i) if onglet == 0 else _rect_r(i)).has_point(p): sur = i
	if bouge and sur >= 0:
		if onglet == 0: choix = sur
		elif sur != recette: recette = sur; _t_fab = -1.0
	if Input.is_action_just_pressed("tirer"):
		if sur >= 0: valider()
		elif Rect2(X0 - 10, 216, 150, 60).has_point(p): _onglet(0)
		elif Rect2(X0 + 150, 216, 260, 60).has_point(p): _onglet(1)
	elif Input.is_action_just_pressed("viser") and sur >= 0 and onglet == 0: jeter()

# ---------------------------------------------------------------- dessin

func _ecrit(p: Vector2, t: String, taille: int, c: Color, al := HORIZONTAL_ALIGNMENT_LEFT, l := -1.0, f: Font = null) -> void: draw_string(f if f else fine, p, t, al, l, taille, c)

func _icone(id: String, r: Rect2, a := 1.0) -> void:
	if icones.has(id): draw_texture_rect(icones[id], r, false, Color(1, 1, 1, a)); return
	# secours sans rendu : silhouette au trait
	var c := r.get_center(); var k := r.size.x * 0.3; var col := Color(CLAIR, 0.6 * a)
	if id.begins_with("cartouches"): for i in 3: var x := c.x + (i - 1) * k * 0.55; draw_polyline(PackedVector2Array([Vector2(x - k * 0.17, c.y + k), Vector2(x - k * 0.17, c.y - k * 0.4), Vector2(x, c.y - k), Vector2(x + k * 0.17, c.y - k * 0.4), Vector2(x + k * 0.17, c.y + k), Vector2(x - k * 0.17, c.y + k)]), col, 1.5, true)
	elif id in ["alcool", "eau", "cocktail"]: draw_polyline(PackedVector2Array([c + Vector2(-k * 0.45, k), c + Vector2(-k * 0.45, -k * 0.2), c + Vector2(-k * 0.17, -k * 0.55), c + Vector2(-k * 0.17, -k), c + Vector2(k * 0.17, -k), c + Vector2(k * 0.17, -k * 0.55), c + Vector2(k * 0.45, -k * 0.2), c + Vector2(k * 0.45, k), c + Vector2(-k * 0.45, k)]), col, 1.5, true)
	elif id.begins_with("bandage"): draw_arc(c, k * 0.8, 0, TAU, 32, col, 1.5, true); draw_arc(c, k * 0.3, 0, TAU, 24, col, 1.5, true); draw_line(c + Vector2(0, k * 0.8), c + Vector2(k * 1.1, k * 0.8), col, 1.5, true)
	else: draw_polyline(PackedVector2Array([c + Vector2(-k, k * 0.6), c + Vector2(-k * 0.8, -k * 0.6), c + Vector2(k * 0.8, -k * 0.7), c + Vector2(k, k * 0.6), c + Vector2(-k, k * 0.6)]), col, 1.5, true)

func _fond(r: Rect2, sel: bool) -> void:
	draw_rect(r, Color(1, 1, 1, 0.095 if sel else 0.035))
	if sel: draw_rect(Rect2(r.position, Vector2(3, r.size.y)), ACCENT)

func _draw() -> void:
	if joueur == null: return
	draw_rect(Rect2(0, 0, 860, size.y), Color(0.012, 0.014, 0.015, 0.80)); draw_polygon(PackedVector2Array([Vector2(860, 0), Vector2(980, 0), Vector2(980, size.y), Vector2(860, size.y)]), PackedColorArray([Color(0.012, 0.014, 0.015, 0.80), Color(0.012, 0.014, 0.015, 0), Color(0.012, 0.014, 0.015, 0), Color(0.012, 0.014, 0.015, 0.80)]))
	_ecrit(Vector2(X0, 256), "Sac", 38, Color(CLAIR, 1.0 if onglet == 0 else 0.38)); _ecrit(Vector2(X0 + 160, 256), "Fabriquer", 38, Color(CLAIR, 1.0 if onglet == 1 else 0.38))
	draw_rect(Rect2(X0 if onglet == 0 else X0 + 160, 272, 66 if onglet == 0 else 168, 2), ACCENT)
	var man := EntreesJoueur.manette_active; _touche(Vector2(X0 + LARGE - 84, 244), "l1", "L1" if man else "A"); _touche(Vector2(X0 + LARGE - 30, 244), "r1", "R1" if man else "E")
	if onglet == 0: _dessine_sac()
	else: _dessine_recettes()

func _dessine_sac() -> void:
	_ecrit(Vector2(_rect(9).position.x, _rect(9).position.y - 12), "Munitions", 16, Color(CLAIR, 0.45))
	for i in 12:
		var r := _rect(i); _fond(r, i == choix)
		var c := contenu(i)
		if c.is_empty():
			if i >= ObjetsJoueur.CASES: _icone(ObjetsJoueur.MUNITIONS[i - ObjetsJoueur.CASES], r.grow(-14), 0.18)
			continue
		_icone(c.id, r.grow(-8))
		if int(c.n) > 1 or i >= ObjetsJoueur.CASES: _ecrit(r.position + Vector2(0, CASE - 12), str(c.n), 21, CLAIR, HORIZONTAL_ALIGNMENT_RIGHT, CASE - 12, gras)
	var s := contenu(choix); var y := _rect(8).end.y + 44
	if s.is_empty(): _ecrit(Vector2(X0, y), "Case vide", 23, Color(CLAIR, 0.4)); _aide(y + 92, [["rond", "Échap", "Fermer"]]); return
	var f := ObjetsJoueur.fiche(s.id); _ecrit(Vector2(X0, y), f.nom, 25, CLAIR); _ecrit(Vector2(X0, y + 32), f.texte, 19, Color(CLAIR, 0.62))
	var a: Array = []
	if f.effet != "": a.append(["croix", "Entrée", {"soin": "Se soigner", "manger": "Manger", "boire": "Boire", "lancer": "Prendre en main", "munitions": "Recharger"}[f.effet]])
	a.append(["carre", "G", "Jeter"]); a.append(["rond", "Échap", "Fermer"]); _aide(y + 92, a)

func _dessine_recettes() -> void:
	for i in ObjetsJoueur.RECETTES.size():
		var q: Dictionary = ObjetsJoueur.RECETTES[i]; var r := _rect_r(i); var ok := joueur.sac.possible(q); var a := 1.0 if ok else 0.45; var res := joueur.sac.resultat(q, arme_fab); _fond(r, i == recette)
		_icone(res[0], Rect2(r.position + Vector2(10, 7), Vector2(100, 100)), a); var nom: String = ObjetsJoueur.fiche(res[0]).nom; if int(res[1]) > 1: nom += "  ×%d" % res[1]
		_ecrit(r.position + Vector2(126, 42), nom if q.id != "cartouches" or i != recette else "‹  %s  ›" % nom, 23, Color(CLAIR, a)); var x := r.position.x + 126.0
		for k: String in q.cout:
			var n := joueur.sac.compter(k); var t := "%s  %d / %d" % [ObjetsJoueur.fiche(k).nom, n, q.cout[k]]; _icone(k, Rect2(x, r.position.y + 58, 42, 42), a)
			_ecrit(Vector2(x + 50, r.position.y + 86), t, 18, Color(CLAIR, 0.72) if n >= int(q.cout[k]) else Color(0.85, 0.42, 0.32, 0.9)); x += 250.0
		if i == recette and _t_fab >= 0.0: draw_rect(Rect2(r.position.x + 3, r.end.y - 3, (r.size.x - 3) * clampf(_t_fab / DUREE_FAB, 0.0, 1.0), 3), ACCENT)
	var y := _rect_r(3).end.y + 62; var l: Array = [["croix", "Entrée", "Fabriquer"]]
	if ObjetsJoueur.RECETTES[recette].id == "cartouches": l.append(["fleches", "‹ ›", "Changer d'arme"])
	l.append(["rond", "Échap", "Fermer"]); _aide(y, l)

func _aide(y: float, l: Array) -> void:
	var x := X0
	for a: Array in l: x += _touche(Vector2(x + 16, y), a[0], a[1]) + 10; _ecrit(Vector2(x, y + 7), a[2], 19, Color(CLAIR, 0.75)); x += fine.get_string_size(a[2], HORIZONTAL_ALIGNMENT_LEFT, -1, 19).x + 34

## Symbole d'une touche, centré sur c ; renvoie sa largeur.
func _touche(c: Vector2, forme: String, clavier: String) -> float:
	if not EntreesJoueur.manette_active or forme in ["l1", "r1"]:
		var l := maxf(30.0, gras.get_string_size(clavier, HORIZONTAL_ALIGNMENT_LEFT, -1, 16).x + 16); var r := Rect2(c.x - 15, c.y - 14, l, 28); draw_rect(r, Color(0, 0, 0, 0.5)); draw_rect(r, Color(CLAIR, 0.6), false, 1.3); _ecrit(Vector2(r.position.x, c.y + 6), clavier, 16, CLAIR, HORIZONTAL_ALIGNMENT_CENTER, l, gras); return l
	draw_circle(c, 15, Color(0, 0, 0, 0.5)); draw_arc(c, 15, 0, TAU, 40, Color(CLAIR, 0.6), 1.3, true)
	match forme:
		"croix": for s: float in [1.0, -1.0]: draw_line(c + Vector2(-6, -6 * s), c + Vector2(6, 6 * s), Color(0.55, 0.68, 0.90), 2.0, true)
		"carre": draw_rect(Rect2(c - Vector2(5.5, 5.5), Vector2(11, 11)), Color(0.84, 0.60, 0.76), false, 2.0)
		"rond": draw_arc(c, 6.5, 0, TAU, 28, Color(0.88, 0.48, 0.42), 2.0, true)
		"fleches": for s: float in [1.0, -1.0]: draw_polyline(PackedVector2Array([c + Vector2(4 * s, -5), c + Vector2(9 * s, 0), c + Vector2(4 * s, 5)]), CLAIR, 1.8, true)
	return 30.0
