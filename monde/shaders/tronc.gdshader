shader_type spatial;
#include "commun.gdshaderinc"
#include "fondu.gdshaderinc"
uniform sampler2D tex : source_color, filter_linear_mipmap_anisotropic;
uniform sampler2D nor : hint_normal, filter_linear_mipmap_anisotropic;
uniform sampler2D orm : filter_linear_mipmap, hint_default_white;
uniform vec4 teinte : source_color = vec4(1.);
uniform float hauteur = 12.; uniform float souplesse = .35; uniform float mousse = .5; uniform float rugueux = .8; uniform float pied = 1.;
uniform bool a_orm = false; uniform vec2 garder = vec2(-100., 1000.);          // hauteurs visibles : souche ou fût abattu
varying float pr; varying vec3 pm; varying vec3 nm; varying float bas;
void vertex() {
	vec3 o = MODEL_MATRIX[3].xyz; pr = presence(o); bas = VERTEX.y * length(MODEL_MATRIX[1].xyz);
	nm = normalize(mat3(MODEL_MATRIX) * NORMAL);
	VERTEX += inverse(mat3(MODEL_MATRIX)) * vent(VERTEX, o, hauteur, souplesse, TIME);
	pm = (MODEL_MATRIX * vec4(VERTEX, 1.)).xyz;
	if (pr == 0. || (ombre_seule && abs(pr) < .5)) VERTEX = vec3(0.);
}
void fragment() {
	if (bas < garder.x || bas > garder.y) discard;
	if (!ombre_seule && absent(pr, FRAGCOORD.xy)) discard;
	vec3 c = texture(tex, UV).rgb * teinte.rgb; float g = bruit(pm.xz * 3. + pm.y * 2.) * .6 + bruit(pm.xz * 11. + pm.y * 9.) * .4;
	float m = mousse * smoothstep(.45, .72, g * .55 + max(nm.y, 0.) * .5 + max(-nm.z, 0.) * .16 + (1. - smoothstep(0., 1.6, bas)) * .3 * pied);
	c = mix(c, vec3(.075, .095, .028) * (.5 + g * 1.1), m);
	c *= mix(.55, 1., smoothstep(-.05, .35, bas * pied + (1. - pied)));      // pied humide et sali
	vec3 o = a_orm ? texture(orm, UV).rgb : vec3(1., rugueux, 0.);
	c *= 1. - bh_pluie * .3;
	ALBEDO = c * .82; NORMAL_MAP = texture(nor, UV).rgb; NORMAL_MAP_DEPTH = 1.2 - m * .5; ROUGHNESS = mix(o.g * .8, .92, m) * (1. - bh_pluie * .4); SPECULAR = .35; AO = o.r * mix(.55, 1., smoothstep(0., .5, bas));
}
