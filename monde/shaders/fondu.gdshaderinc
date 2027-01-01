// passage d'une version à l'autre, par instance, avec tramage. Les ombres coupent net.
uniform vec3 oeil = vec3(0.);
uniform vec2 portee = vec2(0., 60.);   // début, fin
uniform float marge = 5.;
uniform bool ombre_seule = false;
float presence(vec3 o) {
	float d = distance(o.xz, oeil.xz);
	float a = portee.x <= 0. ? 1. : clamp((d - portee.x + marge) / marge, 0., 1.);
	float b = clamp((portee.y - d) / marge, 0., 1.);
	return a >= 1. ? b : -a;            // négatif : apparition (trame complémentaire)
}
bool absent(float p, vec2 f) { float t = fract(52.9829189 * fract(dot(floor(f) + 5.588238 * floor(mod(TIME * 60., 16.)), vec2(.06711056, .00583715)))); return p >= 0. ? p < 1. && t > p : t < 1. + p; }
vec3 vent(vec3 v, vec3 o, float h, float souple, float t) {
	float k = v.y / h; float ph = o.x * .11 + o.z * .07;
	float raf = .55 + .45 * sin(t * .37 + ph * .6) * sin(t * .23 + ph * .4 + 1.7);
	vec2 dir = vec2(.87, -.5);
	vec3 r = vec3(0.);
	r.xz += dir * (sin(t * 1.1 + ph) * .6 + .5) * k * k * souple * raf;
	return r;
}
