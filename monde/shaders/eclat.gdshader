shader_type spatial;
render_mode cull_disabled, depth_draw_never, shadows_disabled, specular_disabled;
#include "commun.gdshaderinc"
// éclaboussures au sol autour de la caméra
uniform sampler2D relief : filter_linear, repeat_disable;
varying float f;
void vertex() {
	float i = float(INSTANCE_ID), t = TIME * 3.6 + h21(vec2(i, 2.2)) * 7., n = floor(t); f = t - n; vec2 b = vec2(h21(vec2(i, n * .37 + 1.)), h21(vec2(i + .5, n * .53 + 6.))) * 15.; vec3 cam = CAMERA_POSITION_WORLD;
	vec2 p = cam.xz + mod(b - cam.xz, 15.) - 7.5; float y = max(texture(relief, (p + 256.5) / 513.).r, 0.); vec3 o = vec3(p.x, y, p.y); float d = distance(o, cam);
	vec2 v = normalize(cam.xz - p + 1e-4); vec3 w = o + vec3(v.y, 0., -v.x) * VERTEX.x * (.03 + f * .05) + vec3(0., VERTEX.y * (.015 + .03 * sin(f * 3.14)), 0.);
	if (d > 7.5 || d < .8 || couvert(o + vec3(0., .4, 0.))) w = cam - vec3(0., 50., 0.);
	VERTEX = (inverse(MODEL_MATRIX) * vec4(w, 1.)).xyz; NORMAL = vec3(0., 1., 0.);
}
void fragment() { vec2 u = vec2(UV.x * 2. - 1., 1. - UV.y); float c = abs(length(u * vec2(1., .9)) - .75); float g = smoothstep(.2, .02, c) * smoothstep(.25, .8, bruit(u * 7. + floor(TIME * 3.6) * 3.)); ALBEDO = vec3(.85, .9, .95); ALPHA = g * (1. - f) * .55; }
void light() { DIFFUSE_LIGHT += LIGHT_COLOR * ATTENUATION * .3; }
