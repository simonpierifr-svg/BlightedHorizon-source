// fonctions communes du monde
// état global, écrit par monde.gd : directions, clarté (1 à 19 h), nuit, crépuscule, pluie, repères de la maison et de la tente
global uniform vec3 bh_soleil; global uniform vec3 bh_astre; global uniform vec3 bh_lune; global uniform vec3 bh_clarte;
global uniform float bh_nuit; global uniform float bh_crep; global uniform float bh_pluie; global uniform mat4 bh_maison; global uniform mat4 bh_tente;
float h21(vec2 p) { vec3 q = fract(vec3(p.xyx) * .1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
vec2 h22(vec2 p) { vec3 q = fract(vec3(p.xyx) * vec3(.1031, .1030, .0973)); q += dot(q, q.yzx + 33.33); return fract((q.xx + q.yz) * q.zy); }
float bruit(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3. - 2. * f); return mix(mix(h21(i), h21(i + vec2(1, 0)), f.x), mix(h21(i + vec2(0, 1)), h21(i + vec2(1, 1)), f.x), f.y); }
float fbm(vec2 p) { float s = 0., a = .5; for (int i = 0; i < 4; i++) { s += a * bruit(p); p = mat2(vec2(1.6, 1.2), vec2(-1.2, 1.6)) * p + 7.3; a *= .5; } return s / .9375; }
float trame(vec2 p) { return fract(52.9829189 * fract(dot(p, vec2(.06711056, .00583715)))); }

// volumes abrités de la pluie (même calcul que MondeLieux.a_couvert)
bool dans_maison(vec3 p) { vec3 q = (bh_maison * vec4(p, 1.)).xyz; return abs(q.x) < 4.86 && abs(q.z) < 3.74 && q.y < 5.5 + (4.1 - abs(q.z)) * .8; }
bool couvert(vec3 p) {
	vec3 q = (bh_maison * vec4(p, 1.)).xyz; float az = abs(q.z);
	if (abs(q.x) < 5.5 && az < 4.55 && q.y < 5.65 + (4.1 - az) * .8) { float b = q.z > 0. ? 1.6 - (4.6 - az) * .35 : -2.4; if (q.y < 3.1 && az < 3.75) b = max(b, q.z < -2.45 ? -.95 : 1.9); if (q.x < b) return true; }
	q = (bh_tente * vec4(p, 1.)).xyz; return abs(q.x) < 3.3 && q.z > -5.1 && q.z < 4.3 && q.y < (abs(q.x) < 2.4 ? 3.9 - abs(q.x) * .48 : 2.75 - (abs(q.x) - 2.4) * 1.7);
}
// ronds de pluie : pente de la surface (deux couches de gouttes)
vec2 ronds(vec2 p, float t) {
	vec2 g = vec2(0.);
	for (int i = 0; i < 2; i++) {
		vec2 u = p * (i == 0 ? 2.6 : 4.1) + float(i) * 7.7, c = floor(u); float k = h21(c + 3.3), f = t * (1.1 + k * .5) + k * 9.; vec2 o = h22(c + floor(f) * 1.7) * .5 + .25; f = fract(f);
		vec2 d = fract(u) - o; float r = length(d), a = f * .42, e = (r - a) * 26.; g += d / (r + 1e-3) * sin(e) * exp(-e * e * .12) * (1. - f) * (1. - f) * step(r, .5);
	}
	return g;
}
