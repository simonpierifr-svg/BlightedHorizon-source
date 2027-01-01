shader_type spatial;
render_mode unshaded, fog_disabled, blend_add, cull_disabled, depth_draw_never, shadows_disabled;
#include "commun.gdshaderinc"
uniform float graine = 0.; uniform float force = 1.;
void vertex() { // face à la caméra, axe vertical
	vec3 o = MODEL_MATRIX[3].xyz; vec2 v = normalize(CAMERA_POSITION_WORLD.xz - o.xz + 1e-4); vec3 r = vec3(v.y, 0., -v.x); vec3 p = o + r * VERTEX.x + vec3(0., VERTEX.y, 0.) + vec3(v.x, 0., v.y) * graine * .04;
	VERTEX = (inverse(MODEL_MATRIX) * vec4(p, 1.)).xyz;
}
void fragment() {
	vec2 u = vec2(UV.x * 2. - 1., 1. - UV.y); float t = TIME * 1.9 + graine * 7.;
	float n = fbm(vec2(u.x * 2.2 + graine * 5., u.y * 2.1 - t)), n2 = fbm(vec2(u.x * 5. - graine * 3., u.y * 4. - t * 1.9));
	u.x += (n - .5) * .75 * u.y; float larg = .62 * pow(1. - u.y, .75) * smoothstep(-.12, .16, u.y);
	float f = 1. - abs(u.x) / max(larg, .001); f = f * 1.1 - n2 * .85 * (.35 + u.y) - max(0., u.y - .35 - n * .55) * 1.6; float k = smoothstep(.0, .55, f);
	ALBEDO = mix(vec3(1., .16, .02), mix(vec3(1., .42, .07), vec3(1., .78, .36), smoothstep(.45, 1., k)), k) * k * force * mix(1., .6, bh_nuit); 
}
