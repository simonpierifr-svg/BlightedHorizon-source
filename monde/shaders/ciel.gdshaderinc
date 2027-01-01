// ciel de fin d'après-midi : la même fonction sert au ciel et aux reflets du lac
vec3 ciel_base(vec3 d, vec3 s) {
	float h = max(d.y, 0.), m = max(dot(d, s), 0.);
	vec3 haut = vec3(.16, .27, .43), milieu = vec3(.46, .54, .60), bas = vec3(.86, .70, .52);
	float cote = .5 + .5 * dot(normalize(d.xz + 1e-5), normalize(s.xz));
	bas = mix(vec3(.52, .54, .57), bas, cote * cote);
	vec3 c = mix(bas, milieu, smoothstep(0., .22, h)); c = mix(c, haut, smoothstep(.12, .8, h));
	c += vec3(1., .62, .28) * (pow(m, 6.) * .28 + pow(m, 40.) * .5 + pow(m, 400.) * 1.4);
	return c;
}
vec3 ciel(vec3 d, vec3 s, bool fin) {
	vec3 c = ciel_base(d, s);
	if (d.y > .015) {
		vec2 u = d.xz / (d.y + .16) * 1.15; float m = max(dot(d, s), 0.);
		vec2 v = u + .5 * vec2(fbm(u * 1.7 + 3.), fbm(u * 1.7 + 9.));
		float n = fbm(v * vec2(1., 1.5)); if (fin) n = n * .82 + .18 * fbm(v * 6.);
		float k = smoothstep(.43, .74, n), ep = smoothstep(.5, .9, n);
		// ombrage : comparaison vers le soleil
		float n2 = fbm((v + normalize(s.xz) * .16) * vec2(1., 1.5)); float lum = clamp(.5 + (n - n2) * 3.2, 0., 1.);
		vec3 nu = mix(vec3(.36, .39, .45), mix(vec3(.88, .80, .72), vec3(1.35, .98, .62), pow(m, 3.)), lum * (1. - ep * .45));
		nu += vec3(1., .6, .3) * pow(m, 14.) * (1. - ep) * 1.2;
		c = mix(c, nu, k * .9 * smoothstep(.015, .16, d.y));
	}
	return c;
}
