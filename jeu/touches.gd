class_name Touches
extends RefCounted
## Dessine la touche d'une action : symboles PS5 à la manette, lettre du clavier réel sinon.

const CLAIR := Color(0.90, 0.89, 0.85)
const PS5: Dictionary = {"avancer": "L", "regarder": "R", "courir": "L3", "crosse": "R3", "sauter": "croix", "accroupir": "rond", "recharger": "carre", "interagir": "triangle",
	"viser": "L2", "tirer": "R2", "objet_suivant": "R1", "objet_precedent": "L1", "lampe": "haut", "soigner": "bas", "cocktail": "droite", "sac": "pave"}
const CLAVIER: Dictionary = {"courir": "Maj", "sauter": "Espace", "viser": "Clic dr.", "tirer": "Clic g.", "objet_suivant": "Molette", "objet_precedent": "Molette", "sac": "Tab", "regarder": "Souris"}
const LETTRES: Dictionary = {"accroupir": KEY_C, "recharger": KEY_R, "interagir": KEY_E, "lampe": KEY_F, "soigner": KEY_H, "cocktail": KEY_G, "crosse": KEY_V}

static func lettre(k: Key) -> String:
	if DisplayServer.get_name() == "headless":
		return OS.get_keycode_string(k)
	var v := DisplayServer.keyboard_get_label_from_physical(k)
	return OS.get_keycode_string(v if v != KEY_NONE else k)

static func clavier(action: String) -> String:
	if action == "avancer":
		return lettre(KEY_W) + lettre(KEY_A) + lettre(KEY_S) + lettre(KEY_D)
	return lettre(LETTRES[action]) if LETTRES.has(action) else str(CLAVIER.get(action, "?"))

static func largeur(action: String) -> float:
	if EntreesJoueur.manette_active:
		return 50.0 if action == "sac" else 36.0
	return maxf(36.0, ThemeDB.fallback_font.get_string_size(clavier(action), HORIZONTAL_ALIGNMENT_LEFT, -1, 19).x + 20.0)

## c : centre de la touche
static func dessiner(s: Control, c: Vector2, action: String, a: float) -> void:
	var fond := Color(0, 0, 0, 0.55 * a)
	var trait_ := Color(CLAIR, 0.85 * a)
	var police := ThemeDB.fallback_font
	if not EntreesJoueur.manette_active:
		var t := clavier(action)
		var l := largeur(action)
		var r := Rect2(c.x - l * 0.5, c.y - 16, l, 32)
		s.draw_rect(r, fond)
		s.draw_rect(r, trait_, false, 1.5)
		s.draw_string(police, Vector2(r.position.x, c.y + 7), t, HORIZONTAL_ALIGNMENT_CENTER, l, 19, Color(CLAIR, a))
		return
	var q := str(PS5.get(action, "croix"))
	match q:
		"croix", "rond", "carre", "triangle":
			s.draw_circle(c, 16, fond)
			s.draw_arc(c, 16, 0, TAU, 40, trait_, 1.5, true)
			match q:
				"croix":
					for d: float in [-1.0, 1.0]:
						s.draw_line(c + Vector2(-6, -6 * d), c + Vector2(6, 6 * d), Color(0.60, 0.70, 0.90, a), 2.2, true)
				"rond":
					s.draw_arc(c, 7.5, 0, TAU, 32, Color(0.90, 0.48, 0.44, a), 2.2, true)
				"carre":
					s.draw_rect(Rect2(c - Vector2(6.5, 6.5), Vector2(13, 13)), Color(0.86, 0.60, 0.78, a), false, 2.2)
				"triangle":
					s.draw_polyline(PackedVector2Array([c + Vector2(0, -8), c + Vector2(7.6, 5), c + Vector2(-7.6, 5), c + Vector2(0, -8), c + Vector2(7.6, 5)]), Color(0.52, 0.80, 0.72, a), 2.2, true)
		"L", "R", "L3", "R3":
			s.draw_circle(c, 17, fond)
			s.draw_arc(c, 17, 0, TAU, 40, trait_, 1.5, true)
			s.draw_circle(c, 11, Color(CLAIR, 0.22 * a))
			s.draw_string(police, c + Vector2(-17, 6), q, HORIZONTAL_ALIGNMENT_CENTER, 34, 17, Color(CLAIR, a))
		"haut", "bas", "gauche", "droite":
			var n: Vector2 = {"haut": Vector2.UP, "bas": Vector2.DOWN, "gauche": Vector2.LEFT, "droite": Vector2.RIGHT}[q]
			for d: Vector2 in [Vector2.UP, Vector2.DOWN, Vector2.LEFT, Vector2.RIGHT]:
				var r := Rect2(c + d * 10.5 - Vector2(5, 5), Vector2(10, 10))
				s.draw_rect(r, Color(CLAIR, a) if d == n else fond)
				s.draw_rect(r, trait_, false, 1.2)
		"pave":
			var r := Rect2(c - Vector2(23, 13), Vector2(46, 26))
			s.draw_rect(r, fond)
			s.draw_rect(r, trait_, false, 1.5)
			s.draw_line(c + Vector2(0, 4), c + Vector2(0, 13), trait_, 1.2)
		_:
			var r := Rect2(c - Vector2(19, 13), Vector2(38, 26))
			s.draw_rect(r, fond)
			s.draw_rect(r, trait_, false, 1.5)
			s.draw_string(police, c + Vector2(-19, 7), q, HORIZONTAL_ALIGNMENT_CENTER, 38, 18, Color(CLAIR, a))
