shader_type spatial;
// fumée et boule de feu éclairées par les vraies lumières : R = émission, G = lumière du dessus, B = côté gauche/droit, A = opacité
render_mode skip_vertex_transform, blend_mix, cull_disabled, depth_draw_never, shadows_disabled, specular_disabled;
#include "planche.gdshaderinc"
uniform sampler2D planche : filter_linear_mipmap, repeat_disable;
uniform vec4 teinte : source_color = vec4(.30, .28, .26, 1.); uniform float feu = 0.; uniform float debut = 0.; uniform float fin = 63.; uniform float courbe = 1.; uniform float apparait = .06; uniform float disparait = .5; uniform float opacite = 1.; uniform float ouverture = .6;
varying vec4 inf; varying float rot; varying float vmi;
void vertex() {
	inf = INSTANCE_CUSTOM; float e = length(MODEL_MATRIX[1].xyz); rot = inf.x; vec2 q = mat2(vec2(cos(rot), sin(rot)), vec2(-sin(rot), cos(rot))) * VERTEX.xy * e;
	VERTEX = (VIEW_MATRIX * vec4(MODEL_MATRIX[3].xyz, 1.)).xyz + vec3(q, 0.); POSITION = PROJECTION_MATRIX * vec4(VERTEX, 1.); NORMAL = vec3(0., 0., 1.); vmi = fract(inf.z * 7.77) > .5 ? -1. : 1.;
}
varying vec4 tx;
void fragment() {
	vec2 u = UV; if (vmi < 0.) u.x = 1. - u.x; float i = mix(debut, fin, pow(inf.y, courbe)); float l = niveau(UV); tx = mix(image8(planche, u, min(i, 63.), l), image8(planche, u, min(i + 1., 63.), l), fract(i)); if (vmi < 0.) tx.b = 1. - tx.b;
	float vie = smoothstep(0., apparait, inf.y) * (1. - smoothstep(disparait, 1., inf.y)); float a = tx.a; a = mix(a * a, a, vie) * vie * opacite * teinte.a; a *= doux(SCREEN_UV, INV_PROJECTION_MATRIX, VERTEX.z, ouverture) * smoothstep(.15, .9, -VERTEX.z);
	ALBEDO = teinte.rgb * mix(.62, 1., tx.g); ALPHA = a * COLOR.a; ROUGHNESS = 1.; AO = mix(.35, 1., tx.g); AO_LIGHT_AFFECT = 0.;
	if (feu > 0.) { float e = tx.r * tx.r * 4.5; float k = clamp(e / 2.2, 0., 1.); vec3 c = mix(vec3(1., .14, .012), vec3(1., .37, .065), smoothstep(.02, .45, k)); c = mix(c, vec3(1., .70, .32), smoothstep(.45, 1., k)); EMISSION = c * e * (.35 + .65 * k) * feu * (1. - .45 * smoothstep(0., .14, inf.y)); }
}
void light() {
	float cote = mix(1. - tx.b, tx.b, clamp(LIGHT.x * -.5 + .5, 0., 1.)); float y = clamp(LIGHT.y, -1., 1.); float l = mix(mix(cote, tx.g, clamp(y * y * sign(y) * .5 + .5, 0., 1.)), cote, .25) * (.55 + .45 * LIGHT.z * .5 + .225);
	// soleil derrière la fumée : bords lumineux, coeur sombre
	float dos = pow(clamp(-LIGHT.z, 0., 1.), 3.) * exp(-tx.a * 4.) * 1.6; DIFFUSE_LIGHT += LIGHT_COLOR * ATTENUATION * (l * l * 1.25 + dos) / PI;
}
