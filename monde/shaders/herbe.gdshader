shader_type spatial;
render_mode cull_disabled;
#include "commun.gdshaderinc"
// herbe placée par la carte graphique : les cellules suivent le joueur, chaque touffe retrouve sa place par hachage
uniform vec3 oeil; uniform float rayon = 40.; uniform float densite = 1.;
uniform sampler2D relief : filter_linear, repeat_disable; uniform sampler2D masque : filter_linear, repeat_disable;
varying vec3 coul; varying float ht; varying float omb;
void vertex() {
	vec3 o = MODEL_MATRIX[3].xyz; vec2 a = h22(o.xz * 7.13 + 3.1); vec2 p = o.xz + (a - .5) * .5;
	vec2 b = h22(p * 3.31 + 17.); float d = distance(p, oeil.xz);
	vec4 q = texture(masque, (p * 2. + 512.5) / 1024.); float y = texture(relief, (p + 256.5) / 513.).r;
	float yx = texture(relief, (p + vec2(1., 0.) + 256.5) / 513.).r, yz = texture(relief, (p + vec2(0., 1.) + 256.5) / 513.).r;
	vec3 N = normalize(vec3(y - yx, 1., y - yz));
	float g = fbm(p * .16 + 50.), g2 = bruit(p * .7);
	float k = mix(.16, 1., q.a) * smoothstep(.28, .55, g * .6 + g2 * .3 + q.a * .25);
	k *= smoothstep(1.2, 2.3, abs(q.r) + g2 * .5) * smoothstep(3.7, 5.2, abs(q.g) + g2);
	k *= smoothstep(.12, .3, y) * smoothstep(.72, .84, N.y);
	k *= smoothstep(6., 15., distance(p, vec2(46., 86.)) + g2 * 5.) * smoothstep(5.6, 8.5, distance(p, vec2(47., -66.)) + g2 * 2.);
	k *= clamp((rayon - d) / (rayon * .35), 0., 1.);
	float ici = step(b.x, k * densite); float e = ici * mix(.55, 1.25, b.y) * mix(.6, 1.15, q.a) * (.7 + .6 * g);
	float larg = 1. + smoothstep(8., rayon, d) * 1.6;       // brins plus larges au loin : même couverture, moins de scintillement
	vec3 v = VERTEX * vec3(1., e, 1.); ht = UV.y;
	float an = b.x * 91.; mat2 r = mat2(vec2(cos(an), sin(an)), vec2(-sin(an), cos(an)));
	vec3 lat = NORMAL * UV.x * larg; v.xz = r * (v.xz * mix(.8, 1.2, b.y) + lat.xz); 
	float t = TIME; float raf = sin(t * 1.5 + p.x * .32 + p.y * .2) * .5 + sin(t * 3.7 + p.x * 1.3) * .18 + .35;
	v.xz += vec2(.87, -.5) * raf * ht * ht * .11 * e;
	vec2 f = p + v.xz - oeil.xz; float df = length(f); v.xz += normalize(f + 1e-4) * (1. - smoothstep(.15, .6, df)) * .22 * ht; v.y *= 1. - .5 * (1. - smoothstep(.15, .6, df));
	vec3 m = vec3(p.x + v.x, y + v.y - .02, p.y + v.z); if (ici < .5) m = vec3(p.x, y - 2., p.y);
	VERTEX = (inverse(MODEL_MATRIX) * vec4(m, 1.)).xyz;
	NORMAL = normalize(mix(N, vec3(r * NORMAL.xz, .6).xzy, .25));
	float sec = smoothstep(.35, .75, bruit(p * .5 + 8.) * .7 + h21(p + UV2.x) * .45);
	coul = mix(vec3(.095, .13, .035), vec3(.33, .25, .11), sec) * mix(.7, 1.25, h21(p * 5. + UV2.x));
	omb = mix(1., .6, q.b);
}
void fragment() {
	ALBEDO = coul * mix(.45, 1.15, ht); ROUGHNESS = .55 - bh_pluie * .2; SPECULAR = .3; AO = mix(.3, 1., ht) * omb; AO_LIGHT_AFFECT = .4;
	BACKLIGHT = coul * vec3(1.3, 1.2, .6) * ht * .8;
	if (!FRONT_FACING) NORMAL = NORMAL;
}
