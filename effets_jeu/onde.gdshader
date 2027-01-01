shader_type spatial;
// anneaux et écume sur l'eau calme ; avance de 0 à 1
render_mode blend_mix, depth_draw_never, shadows_disabled, cull_disabled;
uniform float avance = 0.; uniform float graine = 0.;
float h(vec2 p) { vec3 q = fract(vec3(p.xyx) * .1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float n(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3. - 2. * f); return mix(mix(h(i), h(i + vec2(1, 0)), f.x), mix(h(i + vec2(0, 1)), h(i + vec2(1, 1)), f.x), f.y); }
void fragment() {
	vec2 u = UV * 2. - 1.; float r = length(u); float f = sqrt(avance) * .92; float d = r - f; float env = exp(-d * d * 90.) + .5 * exp(-(d + .17) * (d + .17) * 130.) + .25 * exp(-(d + .32) * (d + .32) * 160.); env *= pow(1. - avance, 1.5);
	float p = cos(d * 62.); vec2 g = u / max(r, .001) * p * env; NORMAL = normalize((VIEW_MATRIX * vec4(g.x * .9, 1., g.y * .9, 0.)).xyz);
	// écume : filaments fins entre des bulles, qui se déchirent en s'étalant
	vec2 w = u * mix(1.35, .9, avance) + (vec2(n(u * 7. + graine), n(u * 7. + 31. + graine)) - .5) * .22; float fi = 1. - abs(n(w * 21. + graine) * 2. - 1.); fi = max(fi, (1. - abs(n(w * 47. + 9.) * 2. - 1.)) * .9); float b = n(w * 9. + graine) * .5 + n(w * 90.) * .25;
	float ec = smoothstep(.72, .97, fi) * smoothstep(.20, .5, b + (.34 - r) * .9 - avance * .45) * (1. - smoothstep(.35, 1., avance)) * smoothstep(.55, .12, r) * .6 + smoothstep(.22, .0, r) * (1. - smoothstep(.0, .3, avance)) * .6;
	ALBEDO = mix(vec3(.03, .05, .05), vec3(.72, .76, .76), ec); ROUGHNESS = mix(.05, .8, ec); SPECULAR = .5; ALPHA = clamp(env * .55 + ec * .8, 0., 1.) * smoothstep(1., .9, r);
}
