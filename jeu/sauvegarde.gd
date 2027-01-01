class_name Sauvegarde
extends RefCounted
## Une partie enregistrée, en JSON versionné. Écriture dans un fichier provisoire puis remplacement : une coupure ne casse rien.

const VERSION := 1
static var chemin: String = "user://partie.json"

static func existe() -> bool:
	return not lire().is_empty()

static func ecrire(d: Dictionary) -> bool:
	d["version"] = VERSION
	var f := FileAccess.open(chemin + ".tmp", FileAccess.WRITE)
	if f == null:
		push_warning("Sauvegarde impossible : " + error_string(FileAccess.get_open_error()))
		return false
	f.store_string(JSON.stringify(d))
	var bon := f.get_error() == OK
	f.close()
	return bon and DirAccess.rename_absolute(chemin + ".tmp", chemin) == OK

static func lire() -> Dictionary:
	if not FileAccess.file_exists(chemin):
		return {}
	var j := JSON.new()
	if j.parse(FileAccess.get_file_as_string(chemin)) != OK or not j.data is Dictionary:
		return {}
	var d: Dictionary = j.data
	return d if int(d.get("version", 0)) == VERSION and d.get("mission") is Dictionary else {}

static func effacer() -> void:
	if FileAccess.file_exists(chemin):
		DirAccess.remove_absolute(chemin)
