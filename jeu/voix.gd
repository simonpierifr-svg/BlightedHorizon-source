class_name Voix
extends Node
## Voix des personnages. Chaque texte affiché a son fichier : sons/voix/<langue>/<empreinte du texte>.ogg (fabriqués par jeu/outils/voix.py).
## Un texte sans fichier s'affiche simplement sans voix.

const LANGUE := "fr"
const SILENCE := 0.45                  ## le sous-titre reste un peu après la voix
static var moi: Voix
static var dites: Dictionary = {}        ## textes dits depuis le lancement (pour les essais)
var _lecteur: AudioStreamPlayer
var texte: String = ""                 ## dernier texte dit à voix haute

static func installer(parent: Node) -> void:
	if moi == null or not is_instance_valid(moi):
		moi = Voix.new()
		moi.name = "Voix"
		parent.add_child(moi)

func _init() -> void:
	_lecteur = lecteur()
	add_child(_lecteur)

func _exit_tree() -> void:
	if moi == self:
		moi = null

static func lecteur() -> AudioStreamPlayer:
	var l := AudioStreamPlayer.new()
	l.bus = &"Voix" if AudioServer.get_bus_index("Voix") >= 0 else &"Master"
	return l

static func chemin(t: String) -> String:
	return "res://sons/voix/%s/%s.ogg" % [LANGUE, t.md5_text().substr(0, 12)]

static func flux(t: String) -> AudioStream:
	if t == "" or not ResourceLoader.exists(chemin(t)):
		return null
	return load(chemin(t)) as AudioStream

## Temps d'affichage : au moins d, jamais moins que la voix, ni que le temps de lire.
static func duree(t: String, d: float) -> float:
	var f := flux(t)
	d = maxf(d, t.length() / 23.0)
	return d if f == null else maxf(d, f.get_length() + SILENCE)

## Une seule voix à la fois : la nouvelle remplace l'ancienne.
static func dire(t: String) -> void:
	if moi == null or not is_instance_valid(moi):
		return
	moi._lecteur.stop()
	moi.texte = ""
	var f := flux(t)
	if f:
		moi._lecteur.stream = f
		moi._lecteur.play()
		moi.texte = t
		dites[t] = true

static func taire() -> void:
	if moi and is_instance_valid(moi) and moi._lecteur.playing:
		moi._lecteur.stop()

static func parle() -> bool:
	return moi != null and is_instance_valid(moi) and moi._lecteur.playing

## Copie des plans d'un film où chaque sous-titre dure autant que sa voix, et chaque plan autant que ses sous-titres.
static func caler(plans: Array) -> Array:
	var l := plans.duplicate(true)
	for p: Dictionary in l:
		var fin := 0.0
		for x: Array in p.get("textes", []):
			var d := duree(x[2], float(x[1]) - float(x[0]))
			x[0] = maxf(float(x[0]), fin + 0.15 if fin > 0.0 else 0.0)
			x[1] = float(x[0]) + d
			fin = x[1]
		p["duree"] = maxf(float(p["duree"]), fin + 0.4 if fin > 0.0 else 0.0)
	return l
