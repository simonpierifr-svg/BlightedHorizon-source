shader_type spatial;
render_mode cull_disabled, diffuse_burley;
#include "commun.gdshaderinc"
#include "fondu.gdshaderinc"
uniform sampler2D tex : source_color, filter_linear_mipmap_anisotropic;
uniform sampler2D nor : hint_normal, filter_linear_mipmap;
uniform vec4 teinte : source_color = vec4(1.);
uniform float hauteur = 12.; uniform float souplesse = .35; uniform float volume = .5; uniform float coupe = .4;
uniform float lueur = .85; uniform float sature = 1.; uniform float battement = .04;
varying float pr; varying vec3 loc; varying float al; varying float cime;
void vertex() {
	vec3 o = MODEL_MATRIX[3].xyz; pr = presence(o);
	al = h21(o.xz * 3.7); loc = VERTEX; float e = length(MODEL_MATRIX[1].xyz);
	float rad = length(VERTEX.xz);
	vec3 w = vent(VERTEX, o, hauteur, souplesse, TIME);
	float t = TIME * 2.3 + dot(VERTEX, vec3(1.7, 2.3, 1.3)) + o.x;
	w += vec3(sin(t), sin(t * 1.31 + 1.), cos(t * .87)) * battement * smoothstep(0., 1.5, rad + VERTEX.y * .1);
	VERTEX += (inverse(mat3(MODEL_MATRIX)) * w) * 1.0;
	vec3 c = vec3(0., clamp(loc.y, hauteur * .15, hauteur * .8) - hauteur * .12, 0.);
	NORMAL = normalize(mix(NORMAL * sign(dot(NORMAL, loc - c) + .001), normalize(loc - c), volume));
	cime = clamp(rad / (hauteur * .2), 0., 1.) * .6 + .4 * clamp(loc.y / hauteur, 0., 1.);
	if (pr == 0. || (ombre_seule && abs(pr) < .5)) VERTEX = vec3(0.);
}
void fragment() {
	if (!ombre_seule && absent(pr, FRAGCOORD.xy)) discard;
	vec4 c = texture(tex, UV);
	// garde la densité quand les mipmaps effacent l'alpha
	vec2 s = vec2(textureSize(tex, 0)); float niv = max(0., .5 * log2(max(dot(dFdx(UV) * s, dFdx(UV) * s), dot(dFdy(UV) * s, dFdy(UV) * s))));
	// mesuré : les aiguilles gardent leur couverture si le seuil monte de 0,40 à 0,50 avec le niveau ; toute hausse d'alpha bouche la couronne.
	// Le seuil est tramé dans les niveaux flous : le TAA en fait un bord duveteux au lieu d'une découpe nette.
	float fl = clamp(niv * .5, 0., 1.); float tr = fract(52.9829189 * fract(dot(floor(FRAGCOORD.xy) + 5.588238 * floor(mod(TIME * 60., 16.)), vec2(.06711056, .00583715))));
	ALPHA = c.a; ALPHA_SCISSOR_THRESHOLD = coupe + fl * (.09 + (tr - .5) * .42);
	float g = dot(c.rgb, vec3(.3, .6, .1));
	vec3 k = mix(vec3(g), c.rgb, sature) * teinte.rgb * mix(vec3(.80, .86, .82), vec3(1.16, 1.06, .84), al);
	k *= mix(.62, 1.35, smoothstep(.04, .30, g));            // creux entre rameaux plus sombres
	float occ = mix(.36, 1., cime);
	ALBEDO = k * mix(.75, 1., cime);
	NORMAL_MAP = texture(nor, UV).rgb; NORMAL_MAP_DEPTH = 1.1;
	ROUGHNESS = .58 - bh_pluie * .22; SPECULAR = .28; AO = occ; AO_LIGHT_AFFECT = .35;
	BACKLIGHT = k * vec3(1.25, 1.15, .55) * lueur * occ;
}
