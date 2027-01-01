shader_type spatial;
render_mode cull_disabled;
#include "commun.gdshaderinc"
#include "fondu.gdshaderinc"
uniform sampler2DArray tex : source_color, filter_linear_mipmap, repeat_disable;
uniform sampler2DArray nor : filter_linear_mipmap, repeat_disable;
varying float pr; varying vec3 id; varying vec3 dr; varying vec3 av; varying float al; varying float ds;
void vertex() {
	vec2 vers_soleil = normalize(bh_astre.xz);
	vec3 o = MODEL_MATRIX[3].xyz; pr = presence(o); al = h21(o.xz * 3.7);
	vec2 v = ombre_seule ? vers_soleil : normalize(oeil.xz - o.xz + 1e-4); av = vec3(v.x, 0., v.y); dr = vec3(v.y, 0., -v.x);
	float e = length(MODEL_MATRIX[1].xyz);
	id = vec3(INSTANCE_CUSTOM.x * 2. + step(.5, INSTANCE_CUSTOM.y), 0., 0.); if (INSTANCE_CUSTOM.z > .5) UV.x = 1. - UV.x; id.y = INSTANCE_CUSTOM.z > .5 ? -1. : 1.; id.z = INSTANCE_CUSTOM.w;
	vec3 p = o + (dr * VERTEX.x + vec3(0., VERTEX.y, 0.)) * e; NORMAL = av;
	ds = dot(dr.xz * VERTEX.x * e, vers_soleil);
	if (pr == 0. || (ombre_seule && abs(pr) < .5)) p = o;
	VERTEX = (inverse(MODEL_MATRIX) * vec4(p, 1.)).xyz;
}
void fragment() {
	if (!ombre_seule && absent(pr, FRAGCOORD.xy)) discard;
	vec4 c = texture(tex, vec3(UV, id.x)); vec2 s = vec2(256., 512.);
	float niv = max(0., .5 * log2(max(dot(dFdx(UV) * s, dFdx(UV) * s), dot(dFdy(UV) * s, dFdy(UV) * s))));
	float fl = clamp(niv * .6 + .3, 0., 1.); float tr = fract(52.9829189 * fract(dot(floor(FRAGCOORD.xy) + 5.588238 * floor(mod(TIME * 60., 16.)), vec2(.06711056, .00583715))));
	ALPHA = c.a; ALPHA_SCISSOR_THRESHOLD = .42 + fl * (.07 + (tr - .5) * .42);
	vec3 n = texture(nor, vec3(UV, id.x)).rgb * 2. - 1.; n.x *= id.y;
	vec3 w = normalize(dr * n.x + vec3(0., n.y, 0.) + av * n.z);
	NORMAL = normalize((VIEW_MATRIX * vec4(w, 0.)).xyz);
	// l'ombre est portée par un plan face au soleil qui coupe ce panneau en son axe : on lit l'ombre devant ce plan
	if (!ombre_seule) LIGHT_VERTEX = VERTEX + (VIEW_MATRIX * vec4(normalize(vec3(bh_astre.x, 0., bh_astre.z)), 0.)).xyz * max(0., 1.5 - ds);
	float f = id.z; // 1 feuillage, 0 bois nu
	vec3 k = c.rgb * mix(vec3(1.), mix(vec3(.80, .86, .82), vec3(1.16, 1.06, .84), al), f);
	if (id.x > 13.5 && id.x < 17.5) k *= id.x < 15.5 ? vec3(1.2, .95, .5) : vec3(.95, 1., .55);
	k *= mix(.62, 1.35, smoothstep(.03, .22, dot(c.rgb, vec3(.3, .6, .1))));
	float cime = clamp(abs(UV.x - .5) * 2.2, 0., 1.) * .5 + .5 * (1. - UV.y);
	ALBEDO = k * mix(.72, 1., cime) * .9; ROUGHNESS = .7; SPECULAR = .2; AO = mix(.5, 1., cime); BACKLIGHT = k * vec3(1.25, 1.15, .55) * .36 * f * cime;
}
