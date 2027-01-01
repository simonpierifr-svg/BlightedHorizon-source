shader_type spatial;
// intérieur des matériaux cassés : pierre, mortier, béton, sable. COLOR.rgb = couleur, COLOR.a = 1 pierre, 0 mortier
#include "res://monde/shaders/commun.gdshaderinc"
uniform sampler2DArray tex_a : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray tex_n : filter_linear_mipmap_anisotropic, repeat_enable;
uniform float couche = -1.; uniform vec4 teinte : source_color = vec4(1.); uniform float echelle = 1.6;
varying vec3 pl; varying vec3 nl; varying vec3 pm;
void vertex() { pl = VERTEX; nl = NORMAL; pm = (MODEL_MATRIX * vec4(VERTEX, 1.)).xyz; }
void fragment() {
	vec3 b = abs(nl), T, B; vec2 u; float c = couche >= 0. ? couche : (COLOR.a > .5 ? 6. : 5.); vec3 t = couche >= 0. ? teinte.rgb : COLOR.rgb;
	if (b.y > b.x && b.y > b.z) { u = pl.xz; T = vec3(1., 0., 0.); B = vec3(0., 0., -1.); } else if (b.x > b.z) { u = vec2(pl.z, -pl.y); T = vec3(0., 0., 1.); B = vec3(0., 1., 0.); } else { u = vec2(pl.x, -pl.y); T = vec3(1., 0., 0.); B = vec3(0., 1., 0.); }
	u += vec2(t.r * 37., t.b * 53.); vec3 a = texture(tex_a, vec3(u * echelle, c)).rgb; vec4 n = texture(tex_n, vec3(u * echelle, c)); float l = dot(a, vec3(.33));
	float moy = c > 5.5 ? .078 : .2; float g = bruit(u * 9.) * .6 + bruit(u * 31.) * .4;
	float l2 = dot(texture(tex_a, vec3(u * echelle * 3.3 + .37, c)).rgb, vec3(.33));
	float gr = clamp(pow(l / moy, 1.3) * .65 + pow(l2 / moy, 1.1) * .35, .3, 2.2); vec3 k = t * gr * (.55 + .75 * g) * mix(vec3(1.), vec3(1.12, .96, .76), smoothstep(.45, .75, bruit(u * 4.3 + 7.)));
	// grain de cassure : piqûres sombres, éclats clairs, relief fin et dessous à l'ombre
	vec2 q = u * 46.; float e0 = bruit(q) * .55 + bruit(q * 2.7 + 3.) * .45, ex = bruit(q + vec2(.5, 0.)) * .55 + bruit(q * 2.7 + 3. + vec2(1.3, 0.)) * .45, ey = bruit(q + vec2(0., .5)) * .55 + bruit(q * 2.7 + 3. + vec2(0., 1.3)) * .45;
	k *= mix(.70, 1.12, smoothstep(.12, .78, e0)); vec3 nw = (INV_VIEW_MATRIX * vec4(NORMAL, 0.)).xyz; k *= mix(.42, .92, smoothstep(-.6, .9, nw.y));
	bool sec = dans_maison(pm); float mou = sec ? 0. : bh_pluie * .7; 
	ALBEDO = k * mix(1., .62, mou); ROUGHNESS = mix(.93, .45, mou); SPECULAR = .25; vec2 nn = (n.xy * 2. - 1.) * 2.0 + vec2(e0 - ex, e0 - ey) * .8;
	T = normalize((VIEW_MATRIX * MODEL_MATRIX * vec4(T, 0.)).xyz); B = normalize((VIEW_MATRIX * MODEL_MATRIX * vec4(B, 0.)).xyz); NORMAL = normalize(NORMAL + T * nn.x + B * nn.y);
}
