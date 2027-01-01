class_name SacJoueur
extends RefCounted
## Contenu du sac. Les munitions ne sont pas dans les cases : ce sont les réserves des armes (joueur.reserves).

signal change
var cases: Array[Dictionary] = []          ## {} ou {"id": String, "n": int}
var joueur: Joueur

func _init(j: Joueur) -> void:
	joueur = j
	for i in ObjetsJoueur.CASES: cases.append({})

static func arme_de(id: String) -> int: return ObjetsJoueur.MUNITIONS.find(id)

func compter(id: String) -> int:
	var a := arme_de(id)
	if a >= 0: return joueur.reserves[a]
	var n := 0
	for c in cases: if c.get("id", "") == id: n += int(c.n)
	return n

func ajouter(id: String, n: int) -> int:
	if n <= 0 or not ObjetsJoueur.existe(id): return 0
	var a := arme_de(id); var pile: int = ObjetsJoueur.fiche(id).pile
	if a >= 0:
		var m := mini(n, maxi(0, int(joueur.vue.fiches[a].reserve_max) - joueur.reserves[a])); joueur.reserves[a] += m; joueur.interface.munitions_changees()
		if m > 0: change.emit()
		return m
	var reste := n
	for c in cases: if c.get("id", "") == id: var m := mini(reste, pile - int(c.n)); c.n += m; reste -= m
	for i in cases.size():
		if reste <= 0: break
		if cases[i].is_empty(): var m := mini(reste, pile); cases[i] = {"id": id, "n": m}; reste -= m
	if reste < n: change.emit()
	return n - reste

func retirer(id: String, n: int) -> bool:
	if n <= 0 or compter(id) < n: return n == 0
	var a := arme_de(id)
	if a >= 0: joueur.reserves[a] -= n; joueur.interface.munitions_changees(); change.emit(); return true
	for i in range(cases.size() - 1, -1, -1):
		if n <= 0: break
		if cases[i].get("id", "") == id:
			var m := mini(n, int(cases[i].n)); cases[i].n -= m; n -= m
			if cases[i].n <= 0: cases[i] = {}
	change.emit(); return true

## Retire dans une case précise (jeter).
func retirer_case(i: int, n: int) -> void:
	if i < 0 or i >= cases.size() or cases[i].is_empty(): return
	cases[i].n -= n
	if cases[i].n <= 0: cases[i] = {}
	change.emit()

func resultat(r: Dictionary, arme: int) -> Array: return [ObjetsJoueur.MUNITIONS[arme], int(r.n[arme])] if r.id == "cartouches" else [str(r.donne), int(r.n)]

func possible(r: Dictionary) -> bool:
	for k: String in r.cout: if compter(k) < int(r.cout[k]): return false
	return true

## "" si c'est fait, sinon la raison du refus (rien n'est alors consommé).
func fabriquer(r: Dictionary, arme: int) -> String:
	if not possible(r): return "Il manque des matériaux"
	var q := resultat(r, arme); var avant := cases.duplicate(true)
	for k: String in r.cout: retirer(k, int(r.cout[k]))
	var pris := ajouter(q[0], q[1])
	if pris == 0 or (arme_de(q[0]) < 0 and pris < int(q[1])): cases = avant; change.emit(); return "Plus de place"
	return ""
