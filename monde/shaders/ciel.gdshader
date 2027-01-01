shader_type sky;
#include "commun.gdshaderinc"
#include "ciel.gdshaderinc"
// le ciel affiché suit les variables globales à chaque image ; la radiance n'est recalculée que lorsque « palier » change (monde.gd)
uniform float palier = 0.;
uniform float force = 1.;
void sky() {
	vec3 d = EYEDIR; vec3 c = ciel(normalize(vec3(d.x, max(d.y, 0.), d.z)), bh_soleil, !AT_CUBEMAP_PASS);
	if (d.y < 0.) c = mix(c, vec3(.10, .095, .07) * bh_clarte, smoothstep(0., .25, -d.y));
	if (!AT_CUBEMAP_PASS) c += mix(vec3(1., .72, .42), vec3(1., .42, .16), bh_crep) * smoothstep(.99955, .9998, dot(d, bh_soleil)) * smoothstep(-.01, .01, d.y) * 18. * (1. - bh_nuit) * (1. - bh_pluie);
	COLOR = c * force;
}
