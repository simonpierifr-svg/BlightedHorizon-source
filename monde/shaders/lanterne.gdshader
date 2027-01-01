shader_type spatial;
// lampe-tempête : seul le verre (crème dans la texture) s'éclaire
uniform sampler2D tex : source_color, filter_linear_mipmap_anisotropic; uniform sampler2D nor : hint_normal, filter_linear_mipmap; uniform sampler2D orm : filter_linear_mipmap;
uniform float force = 0.;
void fragment() {
	vec3 c = texture(tex, UV).rgb, o = texture(orm, UV).rgb; float v = smoothstep(.30, .42, c.g) * smoothstep(.02, .10, c.r - c.b);
	ALBEDO = c; ROUGHNESS = o.g; METALLIC = o.b * (1. - v); AO = o.r; NORMAL_MAP = texture(nor, UV).rgb;
	float n = max(dot(NORMAL, VIEW), 0.); EMISSION = v * force * mix(vec3(1., .42, .10), vec3(1., .70, .34), n) * (.35 + .65 * n * n);
}
