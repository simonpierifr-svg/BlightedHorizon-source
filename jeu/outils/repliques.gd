# Outil : écrit la liste de tout ce qui se dit à voix haute, avec qui parle. godot --headless --path . -s res://jeu/outils/repliques.gd -- sortie.json
extends SceneTree
static var l: Array = []
static var vus := {}

func _init() -> void:
	var f := FileAccess.open(OS.get_cmdline_user_args()[0], FileAccess.WRITE); f.store_string(JSON.stringify(liste(), " ")); f.close()
	print(l.size(), " répliques"); quit()

static func liste() -> Array:
	l = []; vus = {}
	for s: Dictionary in Recit.ETAPES:
		for k: String in ["dit", "dit_fin"]:
			for x: Array in s.get(k, []): m(x[0], "sacha")
		if s.has("rappel") and not s["type"] in ["tenir", "combat"]: m(s["rappel"], "narration")
	for x: Array in Recit.REMARQUES: m(x[6], "sacha")
	m("Le poste a sauté. Il faut relancer l'appel.", "sacha")
	m("Le signal faiblit. Revenez au camp.", "narration"); m("Signal rétabli.", "narration")
	for i in Recit.REPLIQUES.size(): m(Recit.REPLIQUES[i][1], ["vigilant", "ferme", "sacha", "vigilant", "soldat", "vigilant"][i], "radio")
	for x: Array in Recit.ONDES: m(x[3], "elise" if str(x[3]).begins_with("Élise") else "soldat" if str(x[3]).begins_with("Morel") else "sacha", "onde" if str(x[3]).begins_with("Élise") else "radio")
	for f: String in ScenesHistoire.FILMS:
		for p: Dictionary in ScenesHistoire.FILMS[f]:
			for x: Array in p.get("textes", []):
				var t: String = x[2]
				if not "«" in t: m(t, "narration")
				elif f == "intro": m(t, "elise", "radio")
				elif f == "bande": m(t, "elise", "bande")
				else: m(t, "sacha", "radio")
	var qui := {"mot_elise": "elise", "registre": "greffe", "ordre": "officier", "jour12": "pecheur", "barriere": "soldat", "enfant": "mere", "camp": "greffe", "colline": "elise"}
	for k: String in Recit.LECTURES: m(Recit.LECTURES[k][1], qui[k])
	return l

static func m(t: String, qui: String, effet := "") -> void:
	if vus.has(t): return
	vus[t] = true; l.append({"fichier": Voix.chemin(t).get_file(), "texte": t, "qui": qui, "effet": effet})
