shader_type spatial;
// flammes : émission physique (corps noir approché) + suie légère. Planche : RVB = émission, A = suie
render_mode skip_vertex_transform, unshaded, blend_premul_alpha, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
#include "planche.gdshaderinc"
uniform sampler2D planche : filter_linear_mipmap, repeat_disable;
uniform float force = 5.; uniform float suie = .55; uniform float cadence = 30.; uniform float intensite = 1.; uniform vec2 taille = vec2(1.15, 2.); uniform vec2 vent = vec2(.10, .03);
varying vec4 inf; varying float av;
void vertex() {
	float e = length(MODEL_MATRIX[1].xyz); vec3 o = MODEL_MATRIX[3].xyz; vec2 v = normalize(CAMERA_POSITION_WORLD.xz - o.xz + 1e-4); vec3 r = vec3(v.y, 0., -v.x);
	inf = INSTANCE_CUSTOM; av = inf.y; float h = UV.y < .5 ? 1. : 0.; float k = e * mix(.82, 1.18, fract(inf.z * 17.31));
	// légère inclinaison vers la caméra quand on regarde de haut
	vec3 haut = normalize(vec3(0., 1., 0.) + vec3(v.x, 0., v.y) * clamp((CAMERA_POSITION_WORLD.y - o.y) / max(distance(CAMERA_POSITION_WORLD, o), .5), 0., .9) * -.35);
	vec3 p = o + r * VERTEX.x * taille.x * e + haut * (h - .045) * taille.y * k * (.65 + .35 * smoothstep(0., .3, av)); p.xz += vent * h * h * taille.y * k;
	POSITION = PROJECTION_MATRIX * VIEW_MATRIX * vec4(p, 1.); VERTEX = (VIEW_MATRIX * vec4(p, 1.)).xyz;
}
void fragment() {
	vec2 u = UV; if (fract(inf.z * 7.77) > .5) u.x = 1. - u.x; float i = TIME * cadence * mix(.88, 1.15, fract(inf.z * 3.3)) + inf.z * 64. * 11.; float l = niveau(UV);
	vec4 t = mix(image8(planche, u, i, l), image8(planche, u, i + 1., l), fract(i)); vec2 q = t.ra;
	float vie = smoothstep(0., .18, av) * (1. - smoothstep(.62, 1., av)) * intensite; float e = q.x * q.x * 4.5;
	// la flamme meurt en se déchirant, pas en devenant transparente
	e = max(0., e - (1. - vie) * 1.3) * smoothstep(0., .25, vie); float d = doux(SCREEN_UV, INV_PROJECTION_MATRIX, VERTEX.z, .16);
	float k = clamp(e / 2.6, 0., 1.); vec3 c = mix(vec3(1., .17, .018), vec3(1., .40, .075), smoothstep(.02, .42, k)); c = mix(c, vec3(1., .66, .27), smoothstep(.45, 1., k));
	ALBEDO = c * (1. - exp(-e * .85)) * force * (.55 + .75 * k) * d; ALPHA = clamp(q.y * suie * vie * d + (1. - exp(-e)) * .35 * d, 0., 1.);
}
