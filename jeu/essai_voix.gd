# Essai : chaque texte dit a sa voix, les durées suivent, les films sont calés, le menu a son réglage.
extends SceneTree
var n := 0; var ok := 0
func v(t: String, c: bool, d: Variant = "") -> void: n += 1; ok += int(c); print("BH_ESSAI ", "OK " if c else "RATE ", t, "" if c else " : %s" % [d])

func _initialize() -> void:
	for b: String in ["Son", "Musique", "Voix"]: AudioServer.add_bus(); AudioServer.set_bus_name(AudioServer.bus_count - 1, b)
	Voix.installer(root)
	var o: GDScript = load("res://jeu/outils/repliques.gd"); var l: Array = o.call("liste")
	var sans: Array = l.filter(func(x: Dictionary) -> bool: return Voix.flux(x["texte"]) == null); v("toutes les répliques ont une voix (%d)" % l.size(), sans.is_empty(), sans.map(func(x: Dictionary) -> String: return x["texte"].left(40)))
	var longs: Array = l.filter(func(x: Dictionary) -> bool: var f := Voix.flux(x["texte"]); return f != null and (f.get_length() < 0.5 or f.get_length() > 60.0)); v("durées plausibles", longs.is_empty(), longs)
	var t: String = Recit.ONDES[0][3]; v("sous-titre aussi long que la voix", Voix.duree(t, 1.0) > Voix.flux(t).get_length())
	await process_frame
	Voix.dire(t); v("la voix part, sur son bus", Voix.parle() and Voix.moi._lecteur.bus == &"Voix"); Voix.dire("texte inconnu"); v("texte sans voix : silence, pas d'erreur", not Voix.parle())
	Voix.dire(t); Voix.taire(); v("la voix se coupe", not Voix.parle())
	var rep: Array = Recit.REPLIQUES; var chev: Array = []
	for i in rep.size() - 1: if float(rep[i][0]) + Voix.duree(rep[i][1], 6.0) + 0.3 > float(rep[i + 1][0]): chev.append([i, Voix.duree(rep[i][1], 6.0)])
	v("appel : aucune voix ne coupe la précédente", chev.is_empty(), chev); v("appel : dernière voix finie avant la fusée", float(rep[-1][0]) + Voix.duree(rep[-1][1], 6.0) < Recit.DUREE_APPEL, Voix.duree(rep[-1][1], 6.0))
	for f: String in ScenesHistoire.FILMS:
		var bon := true; var tot := 0.0
		for p: Dictionary in Voix.caler(ScenesHistoire.FILMS[f]):
			var fin := 0.0; tot += p["duree"]
			for x: Array in p.get("textes", []): bon = bon and float(x[0]) >= fin and float(x[1]) - float(x[0]) >= Voix.duree(x[2], 0.0) - 0.01 and Voix.duree(x[2], 0.0) < 16.0; fin = x[1]
			bon = bon and p["duree"] >= fin
		v("film %s calé sur les voix (%.0f s)" % [f, tot], bon)
	print("BH_ESSAI total %d/%d" % [ok, n]); quit()
