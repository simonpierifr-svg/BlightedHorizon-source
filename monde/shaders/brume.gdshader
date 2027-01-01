shader_type fog;
#include "commun.gdshaderinc"
uniform float densite = .06; uniform vec4 teinte : source_color = vec4(.9, .88, .84, 1.); uniform float echelle = .09; uniform float vitesse = .25;
void fog() {
	vec3 p = WORLD_POSITION; vec2 q = p.xz * echelle + vec2(TIME * vitesse * echelle, -TIME * vitesse * .4 * echelle);
	float n = fbm(q + p.y * .13) * .7 + bruit(q * 3.1 + p.y * .4) * .3; float h = clamp(UVW.y, 0., 1.);
	float bord = smoothstep(1., .55, length(UVW.xz * 2. - 1.));
	DENSITY = densite * smoothstep(.32, .72, n) * pow(1. - h, 1.6) * bord; ALBEDO = teinte.rgb;
}
