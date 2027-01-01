class_name FuseeDetresse
extends Node3D
## Fusée de détresse posée : lumière, étincelles, fumée rouge haute visible de loin.

var _t: float = 0.0
var _l: OmniLight3D

static func creer() -> FuseeDetresse:
	var n := FuseeDetresse.new()
	var l := OmniLight3D.new()
	l.light_color = Color(1.0, 0.13, 0.06)
	l.omni_range = 26.0
	l.shadow_enabled = true
	l.light_volumetric_fog_energy = 0.7
	l.position.y = 0.35
	n.add_child(l)
	for fumee: bool in [true, false]:
		var p := GPUParticles3D.new()
		p.amount = 70 if fumee else 60
		p.lifetime = 11.0 if fumee else 0.5
		p.visibility_aabb = AABB(Vector3(-20, -2, -20), Vector3(40, 50, 40))
		var m := ParticleProcessMaterial.new()
		m.direction = Vector3.UP
		m.spread = 7.0 if fumee else 32.0
		m.initial_velocity_min = 1.8 if fumee else 2.0
		m.initial_velocity_max = 2.6 if fumee else 4.5
		m.gravity = Vector3(0.12, 0.05, 0.04) if fumee else Vector3(0, -6, 0)
		m.scale_min = 0.6 if fumee else 0.5
		m.scale_max = 1.1 if fumee else 1.0
		var q := QuadMesh.new()
		var s := StandardMaterial3D.new()
		s.billboard_mode = BaseMaterial3D.BILLBOARD_PARTICLES
		s.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
		s.vertex_color_use_as_albedo = true
		var deg := GradientTexture2D.new()
		deg.fill = GradientTexture2D.FILL_RADIAL
		deg.fill_from = Vector2(0.5, 0.5)
		deg.fill_to = Vector2(0.5, 0.0)
		var g := Gradient.new()
		g.set_color(0, Color(1, 1, 1, 0.5 if fumee else 1.0))
		g.set_color(1, Color(1, 1, 1, 0))
		deg.gradient = g
		s.albedo_texture = deg
		var teinte := Gradient.new()
		if fumee:
			q.size = Vector2(1, 1)
			var c := Curve.new()
			c.max_value = 6.0
			c.add_point(Vector2(0, 0.4))
			c.add_point(Vector2(1, 5.5))
			var ct := CurveTexture.new()
			ct.curve = c
			m.scale_curve = ct
			teinte.set_color(0, Color(0.75, 0.12, 0.08, 0.55))
			teinte.set_color(1, Color(0.4, 0.2, 0.18, 0.0))
			s.proximity_fade_enabled = true
		else:
			q.size = Vector2(0.025, 0.025)
			s.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
			s.emission_enabled = true
			s.emission = Color(1, 0.35, 0.15)
			s.emission_energy_multiplier = 6.0
			teinte.set_color(0, Color(1, 0.6, 0.4, 1))
			teinte.set_color(1, Color(1, 0.1, 0.05, 0))
		var tt := GradientTexture1D.new()
		tt.gradient = teinte
		m.color_ramp = tt
		q.material = s
		p.process_material = m
		p.draw_pass_1 = q
		p.position.y = 0.3
		n.add_child(p)
	n._l = l
	return n

func _process(d: float) -> void:
	_t += d
	_l.light_energy = 9.0 + 2.0 * sin(_t * 23.0) + 1.5 * sin(_t * 41.0)
