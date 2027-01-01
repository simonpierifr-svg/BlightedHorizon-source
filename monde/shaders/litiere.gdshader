shader_type spatial;
render_mode cull_disabled;
#include "commun.gdshaderinc"
// feuilles mortes en relief près du joueur (même principe que l'herbe)
uniform vec3 oeil; uniform float rayon = 16.; uniform float densite = 1.;
uniform sampler2D relief : filter_linear, repeat_disable; uniform sampler2D masque : filter_linear, repeat_disable;
varying vec3 coul; varying float omb;
void vertex() {
	vec3 o = MODEL_MATRIX[3].xyz; vec2 p = o.xz + (h22(o.xz * 5.7) - .5) * .6; vec2 b = h22(p * 9.1 + 4.), c = h22(p * 4.7 + 31.); float d = distance(p, oeil.xz);
	vec4 q = texture(masque, (p * 2. + 512.5) / 1024.); float y = texture(relief, (p + 256.5) / 513.).r;
	vec3 N = normalize(vec3(y - texture(relief, (p + vec2(1., 0.) + 256.5) / 513.).r, 1., y - texture(relief, (p + vec2(0., 1.) + 256.5) / 513.).r));
	float k = smoothstep(.35, .7, fbm(p * .3 + 11.)) * mix(1., .3, smoothstep(.6, 1.6, 1.8 - abs(q.r))) * step(.1, y) * step(.8, N.y) * clamp((rayon - d) / 5., 0., 1.) * smoothstep(3.2, 5., abs(q.g) + b.x * 2.5);
	float ici = step(b.x, k * densite); float an = c.x * 6.28; vec3 v = VERTEX * mix(.6, 1.25, c.y);
	v.y = abs(VERTEX.x) * .35 + VERTEX.z * (b.y - .5) * .5 + .006; v.xz = mat2(vec2(cos(an), sin(an)), vec2(-sin(an), cos(an))) * v.xz;
	v.y += dot(v.xz, -N.xz / N.y) ; vec3 m = vec3(p.x + v.x, y + max(v.y, dot(v.xz, -N.xz / N.y) + .004), p.y + v.z); if (ici < .5) m = vec3(p.x, y - 2., p.y);
	VERTEX = (inverse(MODEL_MATRIX) * vec4(m, 1.)).xyz; NORMAL = normalize(N + vec3(b.x - .5, 0., c.y - .5) * .7);
	coul = mix(vec3(.17, .085, .03), vec3(.36, .235, .05), pow(c.y, 2.)); coul = mix(coul, vec3(.09, .055, .03), step(.62, b.y)); omb = mix(1., .6, q.b);
}
void fragment() { float n = smoothstep(.09, .02, abs(UV.x)); ALBEDO = coul * (1. - n * .3); ROUGHNESS = .38; SPECULAR = .4; AO = omb; BACKLIGHT = coul * .4; }
