extends RefCounted
## Zones touchées et corps physique : capsules, masses et articulations montées sur le squelette à l'échelle 1.
const Zone := preload("res://infectes/zone.gd")
## os : [début, fin (os ou point du modèle), rayon, masse, os parent, articulation, ouverture (°), torsion (°), biais (° autour de x, z)]
## articulation : "" racine, "cone", "pli" (ouverture = extension, torsion = flexion)
const ZONES := {
	"Hips": [Vector3(-0.075, 0.86, -0.005), Vector3(0.075, 0.86, -0.005), 0.120, 11.0, "", "", 0, 0, 0, 0],
	"Spine1_012": [Vector3(-0.06, 1.04, 0.045), Vector3(0.06, 1.04, 0.045), 0.118, 11.0, "Hips", "cone", 24, 14, -10, 0],
	"Torso": [Vector3(-0.085, 1.30, 0.045), Vector3(0.085, 1.30, 0.045), 0.150, 17.0, "Spine1_012", "cone", 20, 14, -8, 0],
	"Head": [Vector3(0, 1.62, 0.0), Vector3(0, 1.70, 0.005), 0.100, 5.0, "Torso", "cone", 34, 40, 0, 0],
	"UpperArm.L": ["UpperArm.L", "LowerArm.L", 0.052, 2.6, "Torso", "cone", 72, 40, 25, -35],
	"UpperArm.R": ["UpperArm.R", "LowerArm.R", 0.052, 2.6, "Torso", "cone", 72, 40, 25, 35],
	"LowerArm.L": ["LowerArm.L", "LeftHand_037", 0.042, 1.7, "UpperArm.L", "pli", 18, 115, 0, 0],
	"LowerArm.R": ["LowerArm.R", "Fist.R", 0.042, 1.7, "UpperArm.R", "pli", 18, 115, 0, 0],
	"LeftHand_037": ["LeftHand_037", "LeftHandMiddle2_045", 0.034, 0.8, "LowerArm.L", "cone", 40, 15, 0, 0],
	"Fist.R": ["Fist.R", "RightHandMiddle2_026", 0.034, 0.8, "LowerArm.R", "cone", 40, 15, 0, 0],
	"LeftUpLeg_02": ["LeftUpLeg_02", "LeftLeg_03", 0.080, 8.0, "Hips", "cone", 50, 30, 32, -8],
	"RightUpLeg_06": ["RightUpLeg_06", "RightLeg_07", 0.080, 8.0, "Hips", "cone", 50, 30, 32, 8],
	"LeftLeg_03": ["LeftLeg_03", "LeftFoot_04", 0.056, 4.0, "LeftUpLeg_02", "pli", 18, 112, 0, 0],
	"RightLeg_07": ["RightLeg_07", "RightFoot_08", 0.056, 4.0, "RightUpLeg_06", "pli", 18, 112, 0, 0],
	"LeftFoot_04": ["LeftFootHeel_00", "LeftToeBase_05", 0.042, 1.5, "LeftLeg_03", "cone", 40, 22, 0, 0],
	"RightFoot_08": ["RightFootHeel_010", "RightToeBase_09", 0.042, 1.5, "RightLeg_07", "cone", 40, 22, 0, 0],
}
const DEGATS := {"Head": 4.0, "Torso": 1.0, "Spine1_012": 0.95, "Hips": 0.9, "UpperArm": 0.6, "LowerArm": 0.5, "LeftHand": 0.35, "Fist": 0.35, "LeftUpLeg": 0.7, "RightUpLeg": 0.7, "LeftLeg": 0.55, "RightLeg": 0.55, "LeftFoot": 0.4, "RightFoot": 0.4}

static func facteur(os: String) -> float:
	for k: String in DEGATS: if os.begins_with(k): return DEGATS[k]
	return 1.0

static func partie(os: String) -> String:
	if os == "Head" or os == "Neck": return "tete"
	if "Arm" in os or "Hand" in os or "Fist" in os or "Shoulder" in os: return "bras_g" if (os.ends_with(".L") or os.begins_with("Left")) else "bras_d"
	if "Leg" in os or "Foot" in os or "Toe" in os: return "jambe_g" if os.begins_with("Left") else "jambe_d"
	return "tronc"

static func _point(v: Variant, sk: Skeleton3D) -> Vector3:
	return v if v is Vector3 else sk.get_bone_global_rest(sk.find_bone(v)).origin

## À appeler squelette au repos, dans l'arbre. Rend {nom d'os: zone}.
static func monter(sk: Skeleton3D, sim: PhysicalBoneSimulator3D, infecte: Node3D) -> Dictionary:
	var z := {}; var base := sk.global_transform
	for os: String in ZONES:
		var d: Array = ZONES[os]; var b: Zone = Zone.new()
		b.infecte = infecte; b.name = "Zone_" + os.replace(".", "_"); b.os = os; b.set("bone_name", os)
		b.mass = d[3]; b.friction = 0.9; b.bounce = 0.0
		b.linear_damp_mode = PhysicalBone3D.DAMP_MODE_REPLACE; b.angular_damp_mode = PhysicalBone3D.DAMP_MODE_REPLACE
		b.linear_damp = 0.08; b.angular_damp = 1.2; b.can_sleep = true
		b.collision_layer = 4; b.collision_mask = 0; b.set_meta("os", os); b.set_meta("matiere", "chair")
		var g := sk.get_bone_global_rest(sk.find_bone(os))
		var p0 := _point(d[0], sk); var p1 := _point(d[1], sk); var r: float = d[2]
		var c := CollisionShape3D.new(); var f := CapsuleShape3D.new(); f.radius = r
		var l := p0.distance_to(p1); var long := l + (2.0 * r if d[0] is Vector3 else r * 0.9)
		f.height = maxf(long, r * 2.02); c.shape = f
		var y := (p1 - p0).normalized(); var x := y.cross(Vector3(0.13, 0.2, 0.97)).normalized()
		var mil := (p0 + p1) * 0.5
		if "Foot" in os: mil.y = r - 0.022 + 0.004
		c.transform = g.affine_inverse() * Transform3D(Basis(x, y, x.cross(y)), mil)
		b.add_child(c); sim.add_child(b); z[os] = b
	# articulations : le zéro de chaque limite est la pose présente au moment du montage, d'où les biais
	for os: String in ZONES:
		var d: Array = ZONES[os]; var b: PhysicalBone3D = z[os]
		if d[4] == "": continue
		var g := sk.get_bone_global_rest(sk.find_bone(os)); var pere: PhysicalBone3D = z[d[4]]
		pere.global_transform = base * sk.get_bone_global_rest(sk.find_bone(d[4]))
		if d[5] == "cone":
			var q := Basis(Vector3.RIGHT, deg_to_rad(d[8])) * Basis(Vector3.BACK, deg_to_rad(d[9]))
			b.global_transform = base * Transform3D(q * g.basis, g.origin)
			# axe x de l'articulation dans la longueur du membre
			var axe := Vector3.UP if d[0] is Vector3 else (_point(d[1], sk) - g.origin).normalized()
			b.joint_offset = Transform3D(g.basis.inverse() * _base_x(axe), Vector3.ZERO)
			b.joint_type = PhysicalBone3D.JOINT_TYPE_CONE
			b.set("joint_constraints/swing_span", float(d[6])); b.set("joint_constraints/twist_span", float(d[7]))
		else:
			b.global_transform = base * g
			var gp := sk.get_bone_global_rest(sk.find_bone(d[4]))
			var axe := (g.origin - gp.origin).cross(_point(d[1], sk) - g.origin).normalized()
			var bx := _base_x(axe) # x -> axe ; la charnière tourne autour de z
			b.joint_offset = Transform3D(g.basis.inverse() * Basis(bx.y, bx.z, bx.x), Vector3.ZERO)
			b.joint_type = PhysicalBone3D.JOINT_TYPE_HINGE
			b.set("joint_constraints/angular_limit_enabled", true)
			b.set("joint_constraints/angular_limit_upper", float(d[7])); b.set("joint_constraints/angular_limit_lower", -float(d[6]))
	# les voisins immédiats se traversent, les membres éloignés se heurtent
	for a: String in ZONES:
		for b: String in ZONES:
			if a < b and _voisins(a, b): PhysicsServer3D.body_add_collision_exception(z[a].get_rid(), z[b].get_rid()); PhysicsServer3D.body_add_collision_exception(z[b].get_rid(), z[a].get_rid())
	return z

static func _voisins(a: String, b: String) -> bool:
	var pa: String = ZONES[a][4]; var pb: String = ZONES[b][4]
	return pa == b or pb == a or (pa != "" and pa == pb) or (pa != "" and ZONES[pa][4] == b) or (pb != "" and ZONES[pb][4] == a)

static func _base_x(x: Vector3) -> Basis:
	var h := Vector3.BACK if absf(x.z) < 0.9 else Vector3.UP
	var y := h.cross(x).normalized()
	return Basis(x, y, x.cross(y))
