shader_type spatial;
render_mode cull_back;
#include "commun.gdshaderinc"
uniform sampler2DArray tex_a : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray tex_n : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D masque : filter_linear, repeat_disable;
varying vec3 pm; varying vec3 nm;
// couches : 0 forêt 1 feuilles 2 boue 3 roche 4 prairie 5 sable 6 bitume
void vertex() { pm = (MODEL_MATRIX * vec4(VERTEX, 1.)).xyz; nm = NORMAL; }
void lire(float c, vec2 u, float e, vec2 dx, vec2 dy, float m, out vec4 a, out vec4 n) {
	// anti-répétition : deux lectures tournées et décalées, choisies par un bruit large et le relief
	vec2 v = mat2(vec2(.754, .657), vec2(-.657, .754)) * u * e * .83 + vec2(.37, .61); float k = .83 * e;
	mat2 r = mat2(vec2(.754, .657), vec2(-.657, .754));
	vec4 a1 = textureGrad(tex_a, vec3(u * e, c), dx * e, dy * e), a2 = textureGrad(tex_a, vec3(v, c), r * dx * k, r * dy * k);
	vec4 n1 = textureGrad(tex_n, vec3(u * e, c), dx * e, dy * e), n2 = textureGrad(tex_n, vec3(v, c), r * dx * k, r * dy * k);
	n1.xy = n1.xy * 2. - 1.; n2.xy = n2.xy * 2. - 1.; n2.xy = vec2(.754 * n2.x - .657 * n2.y, .657 * n2.x + .754 * n2.y);
	float t = smoothstep(.35, .65, m + (a2.a - a1.a) * .35);
	a = mix(a1, a2, t); n = mix(n1, n2, t);
}
void melange(float w, float c, vec2 u, float e, vec2 dx, vec2 dy, float m, inout vec4 A, inout vec4 B, inout float som, inout float haut) {
	if (w < .02) return;
	vec4 a, n; lire(c, u, e, dx, dy, m, a, n);
	float hh = a.a * .8 + w * 1.6; float d = .22;
	float k = exp((hh - 1.) * 9.) * smoothstep(.02, .12, w);
	A += a * k; B += n * k; som += k; haut = max(haut, hh);
}
void fragment() {
	vec2 p = pm.xz, dx = dFdx(p), dy = dFdy(p); vec3 N = normalize(nm);
	vec4 q = texture(masque, (p * 2. + 512.5) / 1024.);
	float dist = length(CAMERA_POSITION_WORLD - pm);
	float g = fbm(p * .06), g2 = bruit(p * .55 + 40.), g3 = bruit(p * 2.3), pente = 1. - N.y;
	float ls = q.r + (bruit(p * .4) - .5) * .95 + (g3 - .5) * .22, sen = 1. - smoothstep(1.05, 2.0, abs(ls));
	float lr = abs(q.g) + (g3 - .5) * .18 + (bruit(p * .8) - .5) * .45, rou = 1. - smoothstep(2.95, 3.12, lr), acc = 1. - smoothstep(3.6, 5.4, lr);
	vec2 dc = p - vec2(46., 86.); float cp = 1. - smoothstep(6., 17., length(dc) + (g - .5) * 14.);
	vec2 dm = p - vec2(47., -66.); float mp = 1. - smoothstep(6., 13., length(dm) + (g - .5) * 12.);
	float rive = 1. - smoothstep(.35, 1.25, pm.y + (g - .5) * .9 + (g3 - .5) * .15);
	float roc = smoothstep(.17, .33, pente + (g2 - .5) * .1);
	float w[7];
	w[5] = max(rive * .95, acc * .75 * (1. - rou)); w[6] = rou;
	float reste = (1. - max(w[5], rou)) * (1. - roc);
	w[3] = roc; w[2] = max(sen, max(cp * smoothstep(.35, .6, g2 * .5 + g * .6), mp * .65)) * (1. - rou) * (1. - roc * .7);
	w[2] = max(w[2], rive * smoothstep(.45, .7, g2) * .6);
	reste *= 1. - w[2] * .92; w[5] *= 1. - sen * .8;
	float pr = smoothstep(.3, .75, q.a * (.75 + g * .5)), fe = smoothstep(.42, .62, g * .55 + bruit(p * .23 + 9.) * .5) * (1. - pr * .7);
	w[4] = pr * reste; w[1] = fe * reste * (1. - pr * .5); w[0] = reste * (1. - fe * .8) * (1. - pr * .85);
	vec4 A = vec4(0.), B = vec4(0.); float som = 1e-5, haut = 0.;
	float m = bruit(p * .17 + 5.);
	melange(w[0], 0., p, .42, dx, dy, m, A, B, som, haut); melange(w[1], 1., p, .5, dx, dy, m, A, B, som, haut);
	melange(w[2], 2., p, .27, dx, dy, m, A, B, som, haut); melange(w[4], 4., p, .42, dx, dy, m, A, B, som, haut);
	melange(w[5], 5., p, .4, dx, dy, m, A, B, som, haut); melange(w[6], 6., p, .33, dx, dy, m, A, B, som, haut);
	vec3 nor = vec3(0.);
	if (w[3] > .02) { // roche en triplanaire
		vec3 b = pow(abs(N), vec3(5.)); b /= b.x + b.y + b.z; float e = .22; vec4 a = vec4(0.), n = vec4(0.);
		vec3 dX = dFdx(pm), dY = dFdy(pm);
		if (b.x > .03) { vec2 u = pm.zy * e; a += b.x * textureGrad(tex_a, vec3(u, 3.), dX.zy * e, dY.zy * e); vec4 t = textureGrad(tex_n, vec3(u, 3.), dX.zy * e, dY.zy * e); n.ba += b.x * t.ba; nor += b.x * vec3(0., (t.y * 2. - 1.), (t.x * 2. - 1.)); }
		if (b.z > .03) { vec2 u = pm.xy * e; a += b.z * textureGrad(tex_a, vec3(u, 3.), dX.xy * e, dY.xy * e); vec4 t = textureGrad(tex_n, vec3(u, 3.), dX.xy * e, dY.xy * e); n.ba += b.z * t.ba; nor += b.z * vec3((t.x * 2. - 1.), (t.y * 2. - 1.), 0.); }
		if (b.y > .03) { vec2 u = p * e; a += b.y * textureGrad(tex_a, vec3(u, 3.), dX.xz * e, dY.xz * e); vec4 t = textureGrad(tex_n, vec3(u, 3.), dX.xz * e, dY.xz * e); n.ba += b.y * t.ba; nor += b.y * vec3((t.x * 2. - 1.), 0., -(t.y * 2. - 1.)); }
		float strate = bruit(vec2(pm.y * 2.2 + g * 4., g2 * 1.5)); a.rgb *= .8 + .45 * strate;
		a.rgb = mix(a.rgb, vec3(.085, .10, .035) * (.6 + a.a), smoothstep(.45, .75, N.y * .7 + g2 * .5) * .75); // mousse
		float k = exp((a.a * .8 + w[3] * 1.6 - 1.) * 9.) * smoothstep(.02, .12, w[3]); A += a * k; B.ba += n.ba * k; som += k; nor *= k * 1.5;
	}
	A /= som; B /= som; nor /= som;
	vec3 col = A.rgb; float ao = B.b, rug = B.a;
	float bo = w[2] * (1. - w[3]); vec2 pn = B.xy * mix(1., .42, bo);        // boue lissée par la pluie
	col *= 1. - bo * .12 * (1. - bruit(p * 1.1 + 60.)); col *= mix(vec3(1.), vec3(1.42, 1.18, .92), bo); ao = mix(ao, 1., bo * .65);        // l'occlusion de la texture de boue (0,41 en moyenne) noircissait tout
	col *= 1. - clamp(w[5], 0., 1.) * .38;          // sable encore mouillé : sec et clair, il brûlait face au soleil
	// variation large : casse l'uniformité
	col *= mix(.72, 1.22, fbm(p * .021 + 3.)) * mix(.88, 1.12, g2);
	col = mix(col, col * vec3(1.08, .94, .78), smoothstep(.4, .8, bruit(p * .035 + 70.)) * .6);
	// ornières du sentier
	float orn = exp(-pow((abs(ls) - .72) / .26, 2.)) * sen, bos = exp(-pow((abs(ls) - 1.25) / .2, 2.)) * sen;
	vec2 tg = vec2(dFdx(ls), dFdy(ls));
	// eau : creux des ornières, points bas du camp, flaques de la route
	float creux = orn * .30 + cp * .2 + mp * .1 + rou * .30 + rive * .15;
	float pl = bh_pluie > 0. ? (couvert(pm + vec3(0., .3, 0.)) ? 0. : bh_pluie) : 0.;
	float nap = smoothstep(.66 - pl * .10, .80 - pl * .09, creux + fbm(p * .33 + 21.) * .82 + orn * (fbm(p * 1.1 + 4.) - .5) * .7 - A.a * .20 - pente * 5.);
	nap *= step(.05, creux);
	float mouille = clamp(max(sen * .85, max(rive * (1. - smoothstep(.0, .55, pm.y)), .35 + nap)) + orn * .3 + rou * .4, 0., 1.);
	mouille = max(mouille, pl * .9);
	col *= mix(1., mix(.55, .7, bo), mouille * .8); rug = mix(rug, rug * mix(.55, .78 - pl * .2, bo), mouille);
	col *= 1. - orn * .25; col *= mix(1., .72, bos * .3);
	vec3 n = normalize(vec3(N.x, N.y, N.z) + vec3(pn.x, 0., -pn.y) * (1. - nap) * N.y + nor);
	rug = mix(rug, .035, nap); col = mix(col, col * .38, nap); ao = mix(ao, 1., nap);
	float rid = nap * .012 / (1. + dist * .15); n = normalize(mix(n, vec3(0., 1., 0.) + vec3(bruit(p * 9. + TIME * .6) - .5, 0., bruit(p * 9. + 30. - TIME * .5) - .5) * rid * 2., nap));
	if (pl > 0. && dist < 16.) { vec2 r = ronds(p, TIME) * pl * nap * .45 * smoothstep(16., 5., dist); n = normalize(n + vec3(r.x, 0., r.y)); }
	// sous le couvert, la lumière du ciel baisse
	float ouvert = mix(1., .52, q.b * (1. - sen * .4));
	ALBEDO = col; NORMAL = normalize((VIEW_MATRIX * vec4(n, 0.)).xyz); ROUGHNESS = clamp(rug, .03, 1.); 
	// les flaques ne voient pas le ciel bas : les arbres le cachent (sinon rubans blancs en vue rasante)
	vec3 V = normalize(CAMERA_POSITION_WORLD - pm); float ry = reflect(-V, n).y; SPECULAR = mix(.35, .5 * mix(mix(.22, .5, smoothstep(4., 8., abs(q.g) < 8. ? 8. - abs(q.g) : 0.)), 1., smoothstep(.12, .42, ry)), nap);
	AO = ao * ouvert; AO_LIGHT_AFFECT = .15;
}
