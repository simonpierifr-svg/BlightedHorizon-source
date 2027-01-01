#include "commun.gdshaderinc"
// matériaux de construction. couches : 0 pierre 1 enduit 2 planches 3 bois peint 4 tuiles 5 rouille
uniform sampler2DArray tex_a : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray tex_n : filter_linear_mipmap_anisotropic, repeat_enable;
uniform float couche = 0.; uniform float couche2 = -1.; uniform float echelle = .4; uniform float echelle2 = .4; uniform bool uv = false;
uniform vec4 teinte : source_color = vec4(1.); uniform vec4 teinte2 : source_color = vec4(1.); uniform float mousse = .5; uniform float haut_ruine = 100.; uniform float brillant = 1.; uniform float relief = 1.;
varying vec3 pl; varying vec3 nl; varying vec3 pm; varying vec3 nm; varying float ruine;
#ifdef PERCE
varying float chute;
#endif
void vertex() { pl = VERTEX; nl = NORMAL; pm = (MODEL_MATRIX * vec4(VERTEX, 1.)).xyz; nm = normalize(mat3(MODEL_MATRIX) * NORMAL); ruine = COLOR.r;
#ifdef PERCE
	chute = COLOR.g;
#endif
}
void lire(float c, vec2 u, out vec4 a, out vec4 n) { a = texture(tex_a, vec3(u, c)); n = texture(tex_n, vec3(u, c)); }
void fragment() {
	vec3 b = abs(nl), T, B; vec2 u;
#ifdef PERCE
	vec2 up = b.x > b.z ? pl.zy : pl.xy; float bord_c = chute + (fbm(up * 7.) - .5) * .34 + (bruit(up * 46.) - .5) * .09; if (bord_c > .5) discard;
#endif
	if (uv) { u = UV; T = TANGENT; B = BINORMAL; }
	else if (b.y > .7) { u = pl.xz; T = vec3(1., 0., 0.); B = vec3(0., 0., -1.); } else if (b.x > b.z) { u = vec2(pl.z * -sign(nl.x), -pl.y); T = vec3(0., 0., -sign(nl.x)); B = vec3(0., 1., 0.); } else { u = vec2(pl.x * sign(nl.z), -pl.y); T = vec3(sign(nl.z), 0., 0.); B = vec3(0., 1., 0.); }
	if (!uv) { T = normalize((VIEW_MATRIX * MODEL_MATRIX * vec4(T, 0.)).xyz); B = normalize((VIEW_MATRIX * MODEL_MATRIX * vec4(B, 0.)).xyz); }
	vec4 a, n; lire(couche, u * echelle, a, n);
	if (couche2 >= 0.) { // enduit : trois lectures décalées fondues, plus aucun raccord droit
		vec4 a3, n3; float t = smoothstep(.36, .64, bruit(u * .8 + 5.) * .75 + bruit(u * 3.1) * .25); lire(couche, vec2(u.x * echelle * .81 + .43, u.y * echelle * .81 + .27), a3, n3); a = mix(a, a3, t); n = mix(n, n3, t);
		t = smoothstep(.45, .7, bruit(u * .63 + 41.) * .75 + bruit(u * 2.7 + 8.) * .25); lire(couche, vec2(-u.y, u.x) * echelle * .7 + .15, a3, n3); a = mix(a, a3, t); n.ba = mix(n.ba, n3.ba, t); n.xy = mix(n.xy, vec2(.5), t * .7);
	}
	a.rgb *= teinte.rgb; vec2 nn = (n.xy * 2. - 1.) * relief;
	float g = fbm(u * .55 + pm.y * .2 + 3.), g2 = fbm(u * 2.7 + 11.);
	if (couche2 >= 0.) { // enduit tombé par plaques : la pierre réapparaît
		vec4 a2, n2; lire(couche2, u * echelle2, a2, n2); a2.rgb *= teinte2.rgb;
		float k = g * .75 + g2 * .3 + ruine * .32 + (1. - smoothstep(.1, 1., pl.y)) * .12 - (a.a - .5) * .1;
		float m = smoothstep(.62, .64, k), bord = smoothstep(.57, .62, k) * (1. - m);
		a.rgb = mix(a.rgb * mix(1., .62, bord), a2.rgb, m); nn = mix(nn * 1.3, (n2.xy * 2. - 1.) * .8, m); n.ba = mix(n.ba * vec2(mix(1., .6, bord), 1.), n2.ba, m);
	}
#ifdef PERCE
	{ // tranche claire de l'enduit cassé, puis fissures et poussière autour
		float tr = smoothstep(.43, .47, bord_c), po = smoothstep(.12, .45, bord_c); a.rgb = mix(a.rgb, vec3(.34, .31, .26), po * .45); a.rgb = mix(a.rgb, vec3(.47, .43, .36), tr); nn = mix(nn, vec2(dFdx(bord_c), -dFdy(bord_c)) * 12., tr * .6);
		float fi = abs(bruit(up * 9. + 3.) - .5) + abs(bruit(up * 23.) - .5) * .25; a.rgb *= 1. - .7 * (1. - smoothstep(.0, .035, fi)) * smoothstep(.05, .3, bord_c);
	}
#endif
	// coulures de pluie, saleté du pied, mousse
	float coul = fbm(vec2(u.x * 5., u.y * .35)) * (1. - b.y); a.rgb *= mix(1., .62, smoothstep(.45, .75, coul) * .8);
	a.rgb *= mix(.55, 1., smoothstep(-.1, 1.1, pl.y + (g2 - .5) * .8 + (uv ? 9. : 0.)));
	bool sec = dans_maison(pm);          // à l'abri : ni mousse verte ni pellicule d'eau, mais de la poussière
	float mo = (sec ? .12 : 1.) * mousse * smoothstep(.52, .72, g2 * .6 + g * .25 + max(nm.y, 0.) * .32 + max(-nm.z, 0.) * .1 - a.a * .12); a.rgb = mix(a.rgb, vec3(.07, .088, .026) * (.55 + g2), mo);
	float mouille = .35 + .4 * smoothstep(.4, .8, g);
	if (sec) { mouille = .15; a.rgb = mix(a.rgb, vec3(.17, .145, .115), smoothstep(.3, .75, g2) * max(nm.y, 0.) * .55); }
	else if (bh_pluie > 0.) mouille = mix(mouille, 1.25, bh_pluie * mix(.75, 1., max(nm.y, 0.)));
	ALBEDO = a.rgb * mix(1., .72, mouille); ROUGHNESS = clamp(mix(n.a, n.a * .62, min(mouille, 1.5) * brillant) + mo * .3, .12, 1.); SPECULAR = .4; AO = n.b; AO_LIGHT_AFFECT = .2;
	NORMAL = normalize(NORMAL + T * nn.x * (1. - mo * .5) + B * nn.y * (1. - mo * .5));
}
