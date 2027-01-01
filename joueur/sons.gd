class_name SonsJoueur
extends RefCounted
## Lots de sons tirés au hasard (res://sons/<dossier>/<nom>_NN.ogg), chargés une seule fois.

static var _lots: Dictionary = {}

static func lot(nom: String, hauteur := 0.05, volume := 1.0) -> AudioStream:
	var cle := "%s|%.2f|%.1f" % [nom, hauteur, volume]
	if _lots.has(cle): return _lots[cle]
	var r := AudioStreamRandomizer.new(); r.random_pitch = 1.0 + hauteur; r.random_volume_offset_db = volume
	r.playback_mode = AudioStreamRandomizer.PLAYBACK_RANDOM_NO_REPEATS
	var seul := "res://sons/%s.ogg" % nom
	if ResourceLoader.exists(seul): r.add_stream(-1, load(seul) as AudioStream)
	for i in range(1, 17):
		var f := "res://sons/%s_%02d.ogg" % [nom, i]
		if ResourceLoader.exists(f): r.add_stream(-1, load(f) as AudioStream)
	_lots[cle] = r if r.streams_count > 0 else null
	return _lots[cle]

static func vider() -> void: _lots.clear()

## Bus des bruitages s'il existe (créé par jeu/), sinon le bus principal.
static func bus() -> StringName:
	var i := trouve_bus(["Son", "Sons", "Bruitages", "SFX"]); return AudioServer.get_bus_name(i) if i >= 0 else &"Master"

static func trouve_bus(noms: Array) -> int:
	for n: String in noms: var i := AudioServer.get_bus_index(n); if i >= 0: return i
	return -1

## Son placé dans le monde, libéré tout seul.
static func en_place(parent: Node, nom: String, p: Vector3, db := 0.0, ton := 1.0, portee := 40.0) -> void:
	var s := lot(nom)
	if s == null or not parent.is_inside_tree(): return
	var j := AudioStreamPlayer3D.new(); j.stream = s; j.volume_db = db; j.pitch_scale = ton; j.max_distance = portee; j.unit_size = 5.0; j.bus = bus()
	parent.add_child(j); j.global_position = p; j.finished.connect(j.queue_free); j.play()
