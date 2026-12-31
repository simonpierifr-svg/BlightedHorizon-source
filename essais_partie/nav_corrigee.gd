extends "res://infectes/navigation.gd"
## Même navigation que le jeu, mais cuite plus fin : preuve que le réglage proposé ouvre la porte et l'escalier. Option nav=corrigee.
func _cuire(m: NavigationMesh, src: NavigationMeshSourceGeometryData3D, c: Vector2i) -> void:
	m.cell_size = 0.125; m.cell_height = 0.125; m.agent_radius = 0.375; m.agent_height = 1.75; m.agent_max_climb = 0.5
	m.border_size = 1.0
	super(m, src, c)
