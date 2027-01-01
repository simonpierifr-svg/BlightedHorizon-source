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
	vec3 k = t * mix(.55, 1.5, clamp(l / moy * .5, 0., 1.)) * (.72 + .5 * g);
	bool sec = dans_maison(pm); float mou = sec ? 0. : bh_pluie * .7; 
	ALBEDO = k * mix(1., .62, mou); ROUGHNESS = mix(.93, .45, mou); SPECULAR = .35; vec2 nn = (n.xy * 2. - 1.) * 1.5;
	T = normalize((VIEW_MATRIX * MODEL_MATRIX * vec4(T, 0.)).xyz); B = normalize((VIEW_MATRIX * MODEL_MATRIX * vec4(B, 0.)).xyz); NORMAL = normalize(NORMAL + T * nn.x + B * nn.y);
}
