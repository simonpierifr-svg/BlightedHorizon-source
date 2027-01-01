shader_type sky;
#include "commun.gdshaderinc"
#include "ciel.gdshaderinc"
uniform vec3 soleil = vec3(-.8, .3, .5);
uniform float force = 1.;
void sky() {
	vec3 d = EYEDIR; vec3 c = ciel(normalize(vec3(d.x, max(d.y, 0.), d.z)), soleil, !AT_CUBEMAP_PASS);
	if (d.y < 0.) c = mix(c, vec3(.10, .095, .07), smoothstep(0., .25, -d.y));
	if (!AT_CUBEMAP_PASS) c += vec3(1., .72, .42) * smoothstep(.99955, .9998, dot(d, soleil)) * 18.;
	COLOR = c * force;
}
