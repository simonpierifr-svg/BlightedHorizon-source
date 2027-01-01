shader_type spatial;
render_mode cull_back, ambient_light_disabled, specular_disabled, depth_draw_opaque, shadows_disabled;
#include "commun.gdshaderinc"
#include "ciel.gdshaderinc"
uniform sampler2D ecran : hint_screen_texture, filter_linear_mipmap, repeat_disable;
uniform sampler2D prof : hint_depth_texture, filter_nearest, repeat_disable;
uniform sampler2D relief : filter_linear, repeat_disable;
uniform float ciel_force = 1.; uniform int pas_reflet = 28;
varying vec3 pm;
float onde(vec2 p, float t) {
	float s = 0.; s += sin(dot(p, vec2(.9, .5)) * 1.3 + t * 1.1 + bruit(p * .3) * 4.) * .30; s += sin(dot(p, vec2(-.4, .9)) * 2.3 + t * 1.5 + bruit(p * .5 + 9.) * 4.) * .16;
	s += (bruit(p * 1.9 + vec2(t * .5, -t * .35)) - .5) * .5; s += (bruit(p * 4.7 + vec2(-t * .8, t * .5)) - .5) * .22; s += (bruit(p * 11. + vec2(t * 1.1, t * .9)) - .5) * .07; return s;
}
void vertex() { pm = (MODEL_MATRIX * vec4(VERTEX, 1.)).xyz; VERTEX.y += sin(pm.x * .5 + TIME) * .012 + sin(pm.z * .7 + TIME * 1.3) * .01; }
vec3 vue(vec2 uv, float z, mat4 inv) { vec4 v = inv * vec4(uv * 2. - 1., z, 1.); return v.xyz / v.w; }
void fragment() {
	float t = TIME; float dist = length(CAMERA_POSITION_WORLD - pm);
	float fond = -texture(relief, (pm.xz + 256.5) / 513.).r;                      // profondeur du lac
	float calme = mix(.35, 1., bruit(pm.xz * .035 + t * .01)) * mix(.4, 1., smoothstep(0., 1.2, fond));   // plages lisses et risées
	float e = .05 + dist * .0025; float h0 = onde(pm.xz, t), hx = onde(pm.xz + vec2(e, 0.), t), hz = onde(pm.xz + vec2(0., e), t);
	vec3 n = normalize(vec3((h0 - hx) / e * .055 * calme, 1., (h0 - hz) / e * .055 * calme));
	if (bh_pluie > 0. && dist < 40.) { vec2 r = ronds(pm.xz, t) * bh_pluie * .7 * smoothstep(40., 8., dist); n = normalize(n + vec3(r.x, 0., r.y)); }
	n = normalize(mix(vec3(0., 1., 0.), n, 1. / (1. + dist * .008)));
	vec3 V = normalize(CAMERA_POSITION_WORLD - pm); float F = .02 + .98 * pow(1. - clamp(dot(n, V), 0., 1.), 5.);
	// réfraction
	vec2 uv = SCREEN_UV; float z = texture(prof, uv).r; float lz = -vue(uv, z, INV_PROJECTION_MATRIX).z, sz = -VERTEX.z; float ep = max(lz - sz, 0.);
	vec2 u2 = uv + n.xz * .05 * clamp(ep, 0., 1.5) / (1. + dist * .05); float l2 = -vue(u2, texture(prof, u2).r, INV_PROJECTION_MATRIX).z; if (l2 < sz) { u2 = uv; l2 = lz; } ep = max(l2 - sz, 0.);
	vec3 dessous = textureLod(ecran, u2, clamp(ep * .6, 0., 2.)).rgb;
	vec3 abs_ = exp(-ep * vec3(.62, .36, .42)); vec3 profond = vec3(.022, .032, .022) * bh_clarte;
	vec3 c = dessous * abs_ + profond * (1. - abs_.g);
	// reflets : lancer dans l'image puis ciel
	vec3 R = reflect(-V, n); R.y = abs(R.y) + .003; R = normalize(R); vec3 rv = (VIEW_MATRIX * vec4(R, 0.)).xyz;
	vec3 ref = ciel(normalize(R), bh_soleil, false) * ciel_force;
	// rive boisée hors de l'image : silhouette brumeuse sous l'horizon des arbres
	float face_s = max(dot(normalize(R.xz), normalize(bh_soleil.xz)), 0.); vec3 bois = mix(vec3(.11, .12, .10), vec3(.62, .45, .28), (pow(face_s, 5.) * .8 + .12) * (1. - max(bh_nuit, bh_pluie) * .85)) * bh_clarte; float ray = bruit(R.xz / (abs(R.x) + abs(R.z)) * 60.);
	ref = mix(bois, ref, smoothstep(.13, .20, R.y - ray * .05)); 
	// pas courts au départ puis dichotomie : le point touché ne dépend plus de la trame (sinon points visibles sous le ponton)
	vec3 o = VERTEX; float long_ = .22 + sz * .012, k = long_ * (.35 + trame(FRAGCOORD.xy) * .3), k0 = 0., touche = 0.; vec2 th = uv;
	for (int i = 0; i < pas_reflet; i++) {
		vec3 q = o + rv * k; if (q.z > -.05) break; vec4 pc = PROJECTION_MATRIX * vec4(q, 1.); vec2 u = pc.xy / pc.w * .5 + .5; if (u.x < 0. || u.x > 1. || u.y < 0. || u.y > 1.) break;
		float zz = texture(prof, u).r; float d = -q.z + vue(u, zz, INV_PROJECTION_MATRIX).z;
		if (zz > 0. && d > 0. && d < long_ * 1.8 + .25 + k * .06) {
			float ka = k0, kb = k; for (int j = 0; j < 5; j++) { float km = (ka + kb) * .5; vec3 w = o + rv * km; pc = PROJECTION_MATRIX * vec4(w, 1.); vec2 v2 = pc.xy / pc.w * .5 + .5; float d2 = -w.z + vue(v2, texture(prof, v2).r, INV_PROJECTION_MATRIX).z; if (d2 > 0.) { kb = km; u = v2; } else ka = km; }
			touche = 1.; th = u; break;
		}
		k0 = k; long_ *= 1.24; k += long_;
	}
	if (touche > 0.) { vec2 b = smoothstep(vec2(0.), vec2(.08), th) * smoothstep(vec2(0.), vec2(.08), 1. - th); ref = mix(ref, textureLod(ecran, th, 1.5).rgb, b.x * b.y * .92); }
	c = mix(c, ref, F);
	// écume légère de la rive et débris
	float bord = 1. - smoothstep(.0, .20, fond + (bruit(pm.xz * 1.3 + t * .1) - .5) * .12); float ec = bord * smoothstep(.52, .75, bruit(pm.xz * 5. + vec2(sin(t * .5) * .4, t * .12)) * .6 + bruit(pm.xz * 17.) * .4) * .35;
	c = mix(c, vec3(.42, .39, .33) * bh_clarte, ec);
	float doux = smoothstep(0., .09, min(ep, max(fond + .02, 0.)));                 // rive douce
	c = mix(texture(ecran, uv).rgb * .8, c, doux);
	ALBEDO = vec3(0.); EMISSION = c; ROUGHNESS = .06; NORMAL = normalize((VIEW_MATRIX * vec4(n, 0.)).xyz);
}
void light() {
	vec3 H = normalize(LIGHT + VIEW); float nh = max(dot(NORMAL, H), 0.), nl = max(dot(NORMAL, LIGHT), 0.); float a = .0045; float D = a / (PI * pow(nh * nh * (a - 1.) + 1., 2.));
	float F = .02 + .98 * pow(1. - max(dot(H, VIEW), 0.), 5.); SPECULAR_LIGHT += min(D * F * .25, 14.) * nl * LIGHT_COLOR * ATTENUATION * SPECULAR_AMOUNT;
}
