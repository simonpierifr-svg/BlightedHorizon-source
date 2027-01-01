class_name CocktailLance
extends Node3D
## Bouteille enflammée en vol : trajectoire calculée, brisée au premier obstacle.

const GRAVITE := 9.8
const COUCHES := 1 | 4 | 16 | 512
var vitesse := Vector3.ZERO
var exclus: Array[RID] = []
var eau := -INF
var _age := 0.0
var _axe := Vector3.RIGHT

static func lancer(parent: Node, t: Transform3D, v: Vector3, sans: Array[RID], niveau_eau: float) -> CocktailLance:
	var c := CocktailLance.new(); c.top_level = true; c.transform = t; c.vitesse = v; c.exclus = sans; c.eau = niveau_eau; parent.add_child(c); return c

func _ready() -> void:
	add_to_group("cocktails"); physics_interpolation_mode = Node.PHYSICS_INTERPOLATION_MODE_OFF
	var m := ObjetsJoueur.modele("cocktail"); m.position.y = -0.085; add_child(m); _axe = vitesse.cross(Vector3.UP).normalized() * -1.0
	var f := FeuAuSol.flammes(12, 0.35, 0.17); f.position.y = 0.15; add_child(f)
	var l := OmniLight3D.new(); l.light_color = Color(1.0, 0.55, 0.2); l.light_energy = 1.6; l.omni_range = 5.0; l.position.y = 0.2; add_child(l)

func _physics_process(dt: float) -> void:
	_age += dt; var p := global_position; vitesse.y -= GRAVITE * dt; var q := p + vitesse * dt; var e := get_world_3d().direct_space_state
	var r := PhysicsRayQueryParameters3D.create(p, q + vitesse.normalized() * 0.06, COUCHES, exclus); r.collide_with_areas = true; var h := e.intersect_ray(r)
	if h.is_empty() and q.y < eau: SonsJoueur.en_place(get_parent(), "steps/Water", q, 2.0, 0.8); queue_free(); return   # éteint dans l'eau
	if not h.is_empty(): _briser(h); return
	global_position = q; if _axe.length() > 0.5: global_basis = Basis(_axe, -8.5 * dt) * global_basis
	if _age > 8.0: queue_free()

func _briser(h: Dictionary) -> void:
	var p: Vector3 = h.position + (h.normal as Vector3) * 0.12; var parent := get_parent(); FeuAuSol.bruit(parent, "verre", p, 3.0, randf_range(0.94, 1.06))
	var c := h.collider as Node
	for i in 6:
		if c == null: break
		if c.has_method("toucher"): c.call("toucher", 12.0, h.position, vitesse.normalized(), str((h.collider as Node).get_meta("os", "")), 3.0); break
		c = c.get_parent()
	get_tree().call_group("infectes", "entendre", p, 28.0)
	if p.y < eau + 0.02: queue_free(); return
	FeuAuSol.allumer(parent, p); queue_free()
