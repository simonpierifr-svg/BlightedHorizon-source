shader_type spatial;
render_mode cull_disabled, depth_draw_never, shadows_disabled, specular_disabled;
#include "commun.gdshaderinc"
// gouttes : un seul MultiMesh, chaque brin calcule sa place dans une boîte qui suit la caméra ; rien sous la maison ni la tente
uniform vec3 boite = vec3(22., 13., 22.);
varying float a;
void vertex() {
	float i = float(INSTANCE_ID); vec3 b = vec3(h21(vec2(i, 1.7)), h21(vec2(i, 5.3)), h21(vec2(i, 9.1))); float v = 8. + 2.5 * h21(vec2(i, 13.7));
	vec3 vit = vec3(.9, -v, -.5), cam = CAMERA_POSITION_WORLD, p = b * boite + vit * TIME; p = cam + mod(p - cam, boite) - boite * .5;
	float d = distance(p, cam); a = smoothstep(.5, 1.6, d) * smoothstep(11., 7., d) * (.55 + .45 * b.x);
	vec3 dir = normalize(vit), lat = normalize(cross(dir, p - cam) + 1e-5); vec3 w = p + dir * VERTEX.y * (.5 + .3 * b.y) + lat * VERTEX.x * max(.005, d * 3.8 / (PROJECTION_MATRIX[1][1] * VIEWPORT_SIZE.y));
	if (a <= 0. || couvert(p)) w = cam - vec3(0., 50., 0.);
	VERTEX = (inverse(MODEL_MATRIX) * vec4(w, 1.)).xyz; NORMAL = vec3(0., 1., 0.);
}
void fragment() { float x = 1. - abs(UV.x * 2. - 1.); ALBEDO = vec3(.8, .86, .92); ALPHA = a * x * smoothstep(0., .3, UV.y) * smoothstep(1., .6, UV.y) * .95; ROUGHNESS = 1.; }
void light() { float f = max(dot(-LIGHT, VIEW), 0.); DIFFUSE_LIGHT += LIGHT_COLOR * ATTENUATION * (.5 + .8 * f * f * f * f); }
