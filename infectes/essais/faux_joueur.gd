extends CharacterBody3D
## Joueur factice des essais : reçoit les coups, se déplace selon « va ».
signal mort
var sante := 100.0
var accroupi := false
var lampe := false
var coups := 0
var va := Vector3.ZERO
func _ready() -> void:
	add_to_group("joueur"); collision_layer = 2; collision_mask = 1
	var c := CollisionShape3D.new(); var s := CapsuleShape3D.new(); s.radius = 0.3; s.height = 1.75; c.shape = s; c.position.y = 0.88; add_child(c)
func _physics_process(dt: float) -> void: velocity = Vector3(va.x, velocity.y - 9.8 * dt, va.z); move_and_slide()
func toucher(d: float, _p: Vector3, _dir: Vector3, _os: String, _f: float) -> void: coups += 1; sante -= d
func secouer(_f: float) -> void: pass
