extends SceneTree
## Essais sans image : fluidité, fichier de sauvegarde, reprise de mission.
const E := preload("res://jeu/essai_mission.gd")
class Interf extends RefCounted:
	var auto_qualite := true
	var qualite := 2
	var rendu := 0
	var appels := 0
	func regler_qualite(n: int) -> void: qualite = n; appels += 1
	func _appliquer_rendu() -> void: pass
	func _enregistrer() -> void: pass
class J extends E.FauxJoueur:
	var interface := Interf.new()
	var vivant := true
	var sac := {}
	func etat() -> Dictionary: return {"sante": 55.0, "p": [1, 2, 3]}
	func ajouter_objet(id: String, n: int) -> int: sac[id] = int(sac.get(id, 0)) + n; return n
class M extends E.FauxMonde:
	var heures: Array = []
	func aller_heure(h: float, _d: float) -> void: heures.append(h)
	func pluie(_v: float) -> void: pass
var bon := 0
var rate := 0
func v(n: String, c: bool, d: Variant = "") -> void:
	if c: bon += 1
	else: rate += 1
	print("BH_SUITE ", "OK   " if c else "RATE ", n, " ", d)
func _initialize() -> void: _faire()
func _faire() -> void:
	await process_frame
	Sauvegarde.chemin = "user://essai_partie.json"; Sauvegarde.effacer()
	var mo := M.new(); var j := J.new(); root.add_child(mo); root.add_child(j)
	var f := Fluidite.new(); f.joueur = j; root.add_child(f); f.set_process(false)
	for i in 400: f.mesurer(1.0 / 60.0)
	v("60 images/s : rien ne change", j.interface.qualite == 2 and j.interface.rendu == 0)
	for i in 239: f.mesurer(1.0 / 60.0)
	f._vider(0.0); for i in 200: f.mesurer(0.2 if i % 20 == 0 else 1.0 / 60.0)
	v("à-coups isolés ignorés", j.interface.rendu == 0)
	var suite: Array = []
	for p in 8:
		f._vider(0.0); for i in 170: f.mesurer(1.0 / 40.0)
		suite.append([j.interface.qualite, j.interface.rendu])
	v("40 images/s : descend palier par palier et s'arrête", suite == [[2, 1], [1, 1], [1, 2], [0, 2], [0, 3], [0, 3], [0, 3], [0, 3]], suite)
	j.interface.auto_qualite = false; j.interface.qualite = 3; j.interface.rendu = 0; f.baisser()
	v("réglage automatique coupé : ne touche à rien", j.interface.qualite == 3)
	j.interface.auto_qualite = true; f.baisser(); v("depuis Ultra", j.interface.qualite == 2, [j.interface.qualite, j.interface.rendu])
	v("pas de partie au départ", not Sauvegarde.existe())
	EntreesJoueur.installer(); var m := Mission.new(); root.add_child(m); m.lancer(mo, j, null)
	for i in 10: await process_frame
	m._aller(Recit.rang("batterie")); for i in 4: await process_frame
	v("étape enregistrée par son nom", Sauvegarde.existe() and Sauvegarde.lire().mission.recit == "batterie"); m._quete["batterie"].interagir(j)
	for i in 6: await process_frame
	var d := Sauvegarde.lire(); v("batterie enregistrée, étape suivante", bool(d.mission.batterie) and "batterie" in d.mission.pris and d.mission.recit == "ordre", d.mission)
	m.queue_free(); await process_frame
	var m2 := Mission.new(); root.add_child(m2); m2.lancer(mo, j, null, d.mission)
	v("reprise : même étape, batterie absente du monde", m2.id() == "ordre" and not m2._quete.has("batterie"), m2.id()); m2.queue_free()
	for x: Array in [[{"etape": 0}, "depart"], [{"etape": 1}, "convoi"], [{"etape": 1, "batterie": true, "pris": ["batterie"]}, "falaise"], [{"etape": 1, "fusible": true, "batterie": true, "pris": ["batterie", "fusible"]}, "retour"], [{"etape": 2, "batterie": true, "fusible": true}, "appel"], [{"etape": 4}, "ponton"]]:
		var mm := Mission.new(); root.add_child(mm); mm.lancer(mo, j, null, x[0]); v("partie de la version 2, étape %s" % x[0].etape, mm.id() == x[1], mm.id()); if x[1] == "ponton": v("reprise au ponton : fusée et radio allumées", mm._fusee != null and mm.radio.allumee); v("le soir suit l'histoire", mo.heures.back() == 23.0, mo.heures.back())
		mm.queue_free(); await process_frame
	var a := FileAccess.open(Sauvegarde.chemin, FileAccess.WRITE); a.store_string("{abîmé"); a.close(); v("fichier abîmé ignoré", not Sauvegarde.existe()); Sauvegarde.effacer()
	print("BH_SUITE BILAN ", bon, " / ", bon + rate); quit()
