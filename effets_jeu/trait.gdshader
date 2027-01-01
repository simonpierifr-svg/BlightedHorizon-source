shader_type spatial;
// étincelle ou goutte étirée selon sa vitesse (axe Y de la particule)
render_mode skip_vertex_transform, unshaded, blend_add, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
uniform vec3 chaud = vec3(1., .50, .16); uniform vec3 froid = vec3(1., .16, .02); uniform float force = 11.;
varying float vie; varying float al;
void vertex() {
	vec3 o = (VIEW_MATRIX * vec4(MODEL_MATRIX[3].xyz, 1.)).xyz, a = (VIEW_MATRIX * vec4(MODEL_MATRIX[1].xyz, 0.)).xyz; vec3 s = normalize(cross(a, o)) * length(MODEL_MATRIX[0].xyz);
	float w = max(length(s) * .02, -o.z * .0016) / .02; VERTEX = o + a * VERTEX.y + normalize(s) * VERTEX.x * w; POSITION = PROJECTION_MATRIX * vec4(VERTEX, 1.); vie = INSTANCE_CUSTOM.y; al = fract(INSTANCE_CUSTOM.z * 13.7);
}
void fragment() { float x = 1. - abs(UV.x * 2. - 1.); float y = UV.y; float f = x * x * smoothstep(0., .12, y) * pow(1. - y, 1.4); f *= (1. - smoothstep(.35 + .4 * al, 1., vie)) * (.7 + .3 * sin(TIME * 60. + al * 90.)); ALBEDO = mix(chaud, froid, smoothstep(.0, .7, vie + y * .3)) * f * force; }
