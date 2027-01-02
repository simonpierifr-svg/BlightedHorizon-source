extends Node3D
## Essai sans image : faux monde, faux joueur. godot --headless --fixed-fps 30 --path . res://jeu/essai_mission.tscn
class FauxMonde extends Node3D:
	func hauteur(_x: float, _z: float) -> float: return 0.0
	func lieu(n: String) -> Transform3D: return Transform3D(Basis(), {"maison": Vector3(50, 0, 0), "maison_etage": Vector3(50, 3, 4), "camp": Vector3(0, 0, -50), "radio": Vector3(2, 0.8, -50), "route": Vector3(-50, 0, 0), "ponton": Vector3(0, 0, 60), "colline": Vector3(80, 30, 80)}[n])
class FauxJoueur extends Node3D:
	signal mort
	var actif := true
	var mun := 0
	var soin := 0.0
	var obj := ""
	var dits: Array = []
	func ajouter_munitions(_a: String, n: int) -> void: mun += n
	func soigner(n: float) -> void: soin += n
	func message(t: String, _d: float) -> void: dits.append(t)
	func objectif(t: String) -> void: obj = t
class FausseMeute extends Node:
	var n: Array = []
	func vague(_c: Vector3, k: int) -> void: n.append(k)
var ok := 0
var ko := 0
func v(nom: String, c: bool) -> void:
	if c: ok += 1
	else: ko += 1
	print("BH_ESSAI ", "OK " if c else "RATE ", nom)
func passer(s: float) -> void:
	for i in int(s * 30.0): await get_tree().process_frame
func boutons() -> void:
	# passe les films et referme les feuilles
	await get_tree().process_frame
func _ready() -> void:
	process_mode = Node.PROCESS_MODE_ALWAYS
	EntreesJoueur.installer()
	Sauvegarde.chemin = "user://essai_mission.json"; Sauvegarde.effacer()
	var mo := FauxMonde.new(); var j := FauxJoueur.new(); var me := FausseMeute.new()
	add_child(mo); add_child(j); add_child(me)
	for n: String in ScenesHistoire.FILMS:
		var bon := true
		for p: Dictionary in Voix.caler(ScenesHistoire.FILMS[n]):
			for x: Array in p.get("textes", []): bon = bon and float(x[1]) <= float(p["duree"]) and float(x[1]) - float(x[0]) >= str(x[2]).length() / 24.0
			for x: Array in p.get("sons", []): bon = bon and (x[1] == "souffle" or ResourceLoader.exists(x[1]))
			for a: Dictionary in p.get("acteurs", []): bon = bon and ResourceLoader.exists("res://import/Infecte_%s/Infecte_%s.gltf" % [a.modele, a.modele])
		v("film %s : textes lisibles, sons et figurants présents" % n, bon)
	for s: Dictionary in Recit.ETAPES:
		if s.has("cine"): v("film de %s existe" % s.id, ScenesHistoire.FILMS.has(s.cine))
		if s.has("lire"): v("feuille de %s existe" % s.id, Recit.LECTURES.has(s.lire))
		if s.type != "fin": v("%s : objectif et rappel" % s.id, str(s.objectif) != "" and s.has("rappel"))
	var c := Cinematique.new(); var f := [false]; c.finie.connect(func() -> void: f[0] = true); add_child(c); c.lancer(mo, j, ScenesHistoire.FILMS["intro"])
	await passer(29.0); v("l'intro se finit seule", f[0])
	var m := Mission.new(); add_child(m); m.lancer(mo, j, me); await passer(0.5)
	var vus: Array = []; var garde := 0
	while not m.finie() and garde < 4000:
		garde += 1; await passer(0.3)
		if m.film: m.film.passer(); continue
		if m.lecture: m.lecture._t = 1.0; m.lecture.fermer(); continue
		if not vus.has(m.id()): vus.append(m.id()); v("%s : objectif affiché" % m.id(), j.obj == m.e()["objectif"]); v("%s : joueur libre, jeu en marche" % m.id(), j.actif and not get_tree().paused)
		match str(m.e()["type"]):
			"aller": j.position = m._but() + Vector3(1, 0, 1)
			"objet": m._quete[m.id()].interagir(j)
			"radio": m.radio.interagir(j)
			"combat": m._t = 999.0
			"tenir": j.position = mo.lieu("camp").origin
	v("toutes les étapes jouées dans l'ordre", vus.size() == Recit.ETAPES.size() - 1)
	v("vagues " + str(me.n), me.n == [3, 5, 5, 6, 8]); v("radio allumée, fusée, bateau", m.radio.allumee and m._fusee != null)
	v("munitions du camion", j.mun == 100); await passer(6.0); v("écran de fin", m._fin != null and not j.actif)
	print("BH_ESSAI total ", ok, "/", ok + ko); get_tree().quit()
