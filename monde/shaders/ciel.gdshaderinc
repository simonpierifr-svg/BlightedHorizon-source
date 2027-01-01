// ciel de 19 h à la pleine nuit : la même fonction sert au ciel et aux reflets du lac (commun.gdshaderinc à inclure avant)
vec3 ciel_base(vec3 d, vec3 s) {
	float h = max(d.y, 0.), m = max(dot(d, s), 0.), cr = bh_crep;
	vec3 haut = mix(vec3(.16, .27, .43), vec3(.085, .135, .27), cr), milieu = mix(vec3(.46, .54, .60), vec3(.30, .28, .37), cr), bas = mix(vec3(.86, .70, .52), vec3(.95, .44, .22), cr);
	float cote = .5 + .5 * dot(normalize(d.xz + 1e-5), normalize(s.xz));
	bas = mix(mix(vec3(.52, .54, .57), vec3(.27, .25, .35), cr), bas, cote * cote);
	vec3 c = mix(bas, milieu, smoothstep(0., .22, h)); c = mix(c, haut, smoothstep(.12, .8, h));
	c += mix(vec3(1., .62, .28), vec3(1., .40, .14), cr) * (pow(m, 6.) * .28 + pow(m, 40.) * .5 + pow(m, 400.) * 1.4) * (1. - bh_nuit);
	if (bh_nuit > 0.) {
		float l = max(dot(d, bh_lune), 0.);
		vec3 n = mix(mix(vec3(.030, .038, .055), vec3(.052, .050, .058), cote * cote), vec3(.021, .031, .054), smoothstep(0., .22, h)); n = mix(n, vec3(.010, .016, .034), smoothstep(.12, .8, h));
		n += vec3(.50, .64, .90) * (pow(l, 8.) * .035 + pow(l, 90.) * .09 + pow(l, 900.) * .25); c = mix(c, n, bh_nuit);
	}
	return c;
}
vec3 etoiles(vec3 d) {
	vec3 c = vec3(0.);
	for (int i = 0; i < 2; i++) {
		vec3 p = d * (i == 0 ? 95. : 170.), k = floor(p); float a = h21(k.xy + k.z * 17.3 + float(i) * 51.), b = h21(k.zx + k.y * 9.1);
		if (a > (i == 0 ? .975 : .95)) { vec3 o = vec3(.3) + .4 * vec3(b, h21(k.yz + 4.), h21(k.xz + 8.)); float r = length(fract(p) - o); c += mix(vec3(.75, .85, 1.), vec3(1., .86, .68), b) * smoothstep(.17, .0, r) * (.12 + 1.6 * pow(b, 6.)) * (i == 0 ? 1. : .45); }
	}
	float v = 1. - abs(dot(d, normalize(vec3(.55, .42, .72)))); v = smoothstep(.72, 1., v) * (.4 + .6 * fbm(d.xz * 5. + d.y * 3.)); return c + vec3(.016, .019, .028) * v;
}
vec3 ciel(vec3 d, vec3 s, bool fin) {
	vec3 c = ciel_base(d, s); float voile = 0.;
	if (d.y > .015) {
		vec2 u = d.xz / (d.y + .16) * 1.15; float m = max(dot(d, s), 0.);
		vec2 v = u + .5 * vec2(fbm(u * 1.7 + 3.), fbm(u * 1.7 + 9.));
		float n = fbm(v * vec2(1., 1.5)); if (fin) n = n * .82 + .18 * fbm(v * 6.);
		float k = smoothstep(.43, .74, n), ep = smoothstep(.5, .9, n);
		// ombrage : comparaison vers le soleil
		float n2 = fbm((v + normalize(s.xz) * .16) * vec2(1., 1.5)); float lum = clamp(.5 + (n - n2) * 3.2, 0., 1.);
		vec3 nu = mix(mix(vec3(.36, .39, .45), vec3(.20, .19, .26), bh_crep), mix(mix(vec3(.88, .80, .72), vec3(.66, .40, .34), bh_crep), mix(vec3(1.35, .98, .62), vec3(1.5, .62, .28), bh_crep), pow(m, 3.)), lum * (1. - ep * .45));
		nu += vec3(1., .6, .3) * pow(m, 14.) * (1. - ep) * 1.2 * (1. - bh_nuit);
		if (bh_nuit > 0.) { float l = max(dot(d, bh_lune), 0.); nu = mix(nu, mix(vec3(.012, .016, .026), vec3(.040, .050, .072) + vec3(.12, .15, .2) * pow(l, 10.), lum * (1. - ep * .5)), bh_nuit); }
		voile = k * .9 * smoothstep(.015, .16, d.y) * (1. - .6 * bh_nuit); c = mix(c, nu, voile);
	}
	if (fin && bh_nuit > 0. && d.y > 0.) {
		float x = dot(d, bh_lune), r = smoothstep(.99975, .99981, x); vec3 e = etoiles(d) * smoothstep(.0, .25, d.y) * (1. - r); vec2 t = vec2(dot(d, normalize(cross(bh_lune, vec3(0., 1., 0.)))), d.y - bh_lune.y) * 130.;
		c += (e * bh_nuit * bh_nuit + vec3(.95, .97, 1.) * r * (.55 + .6 * fbm(t + 5.)) * bh_nuit) * (1. - voile * .85) * (1. - bh_pluie * .97);
	}
	if (bh_pluie > 0.) { // plafond bas et gris
		vec3 g = mix(mix(vec3(.30, .32, .35), vec3(.16, .16, .20), bh_crep), vec3(.021, .026, .036), bh_nuit) * (.75 + .5 * fbm(d.xz / (d.y + .3) * 1.6)) * mix(1.25, .9, smoothstep(0., .5, d.y)); c = mix(c, g, bh_pluie * .88);
	}
	return c;
}
