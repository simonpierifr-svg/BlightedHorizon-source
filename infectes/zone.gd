extends PhysicalBone3D
## Zone touchée d'un infecté, qui devient l'os physique de son corps à la mort.
var infecte: Node3D
var os := ""

func toucher(degats: float, point: Vector3, direction: Vector3, _os: String, force: float) -> void:
	if is_instance_valid(infecte): infecte.toucher(degats, point, direction, os, force)
