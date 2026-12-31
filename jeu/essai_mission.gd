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
func objet(m: Node, texte: String) -> Node:
	for c in m.get_children():
		if c is ObjetMission and c.texte_action().begins_with(texte): return c
	return null
func _ready() -> void:
	var mo := FauxMonde.new(); var j := FauxJoueur.new(); var me := FausseMeute.new()
	add_child(mo); add_child(j); add_child(me)
	var intro := IntroFilmee.new(); var f := [false]; intro.finie.connect(func() -> void: f[0] = true); add_child(intro); intro.lancer(mo)
	await passer(19.5); v("intro finie seule", f[0])
	var m := Mission.new(); add_child(m); m.lancer(mo, j, me)
	v("objectif camp", j.obj.contains("camp"))
	j.position = Vector3(3, 0, -45); await passer(1.0); v("arrivee au camp", m.etape == Mission.Etape.CHERCHER)
	m.radio.interagir(j); v("radio incomplete", m.etape == Mission.Etape.CHERCHER and not m.radio.allumee)
	objet(m, "Prendre la batterie").interagir(j); v("objectif restant : fusible seul", j.obj.contains("fusible") and not j.obj.contains("batterie"))
	objet(m, "Prendre le fusible").interagir(j); v("objectif retour radio", j.obj.contains("Retourner"))
	objet(m, "Prendre les munitions").interagir(j); v("munitions", j.mun > 0)
	objet(m, "Se soigner").interagir(j); v("soin", j.soin == 60.0)
	m.radio.interagir(j); v("pret a appeler", m.etape == Mission.Etape.APPEL)
	m.radio.interagir(j); v("appel lance", m.etape == Mission.Etape.TENIR and m.radio.allumee)
	await passer(91.0); v("trois vagues " + str(me.n), me.n == [5, 6, 8]); v("cinq repliques", m._replique == 5); v("depart", m.etape == Mission.Etape.PARTIR and m._fusee != null)
	j.position = Vector3(0, 0, 59); await passer(1.0); v("fin", m.etape == Mission.Etape.FINI and not j.actif)
	print("BH_ESSAI total ", ok, "/", ok + ko); get_tree().quit()
