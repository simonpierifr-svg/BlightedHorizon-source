shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_back, diffuse_burley, specular_schlick_ggx;
// Peau et vêtements détrempés. CUSTOM0 = position de repos : boue, eau et sang restent collés au corps animé.
uniform sampler2D couleur : source_color, filter_linear_mipmap_anisotropic;
uniform sampler2D relief : hint_normal, filter_linear_mipmap_anisotropic;
uniform sampler2D bruit : filter_linear_mipmap, repeat_enable;
uniform sampler2D detail_peau : filter_linear_mipmap_anisotropic, repeat_enable;  // pente (rg) et hauteur (b) : pores, sillons
uniform sampler2D detail_tissu : filter_linear_mipmap_anisotropic, repeat_enable; // trame
uniform float uv_corps = 0.38; // unités UV par mètre, mesurées sur chaque modèle
uniform float uv_tete = 0.75;
uniform float torse_nu = 0.0;
uniform float graine = 0.0;
uniform float humide : hint_range(0, 1) = 0.7;
uniform float sale : hint_range(0, 1) = 0.6;
uniform float terne : hint_range(0, 1) = 0.35;
uniform float vernis : hint_range(0, 1) = 0.0; // combinaison plastifiée
uniform vec3 teinte = vec3(1.0);
uniform vec3 oeil_g = vec3(0.0, -9.0, 0.0);
uniform vec3 oeil_d = vec3(0.0, -9.0, 0.0);
uniform float oeil_r = 0.013;
uniform float regard : hint_range(0, 1) = 1.0; // reflet des yeux, éteint à la mort
uniform float sechage = 0.0;
uniform int nb_taches = 0;
uniform vec4 taches[14]; // xyz position de repos, w rayon
varying vec3 repos;
varying vec3 repos_n;

void vertex() {
	repos = CUSTOM0.xyz;
	repos_n = NORMAL;
}

void fragment() {
	vec3 p = repos + vec3(graine * 0.37, graine * 0.11, 0.0);
	vec2 uvp = vec2(p.x + p.z, p.y);
	vec4 b1 = texture(bruit, uvp * 1.3);
	vec4 b2 = texture(bruit, vec2(p.x - p.z, p.y) * 4.7);
	vec4 coul = textureLod(bruit, vec2((p.x + p.z * 0.7) * 5.0, p.y * 0.35), 1.0); // coulures verticales
	vec3 c = texture(couleur, UV).rgb;
	float l = dot(c, vec3(0.2126, 0.7152, 0.0722));
	// plaies déjà peintes dans la texture : rouge sombre sans jaune, elles restent humides
	float plaie_t = smoothstep(0.55, 0.78, (c.r - c.g) / max(c.r, 0.01)) * (1.0 - smoothstep(0.05, 0.14, (c.g - c.b) / max(c.r, 0.01))) * (1.0 - smoothstep(0.10, 0.22, l)) * smoothstep(0.015, 0.05, c.r);
	// peau : chaude et claire, seulement tête, cou et mains
	float zone_p = max(smoothstep(1.46, 1.52, repos.y), smoothstep(0.36, 0.40, abs(repos.x)) * (1.0 - smoothstep(0.95, 1.02, repos.y)));
	zone_p = max(zone_p, torse_nu * smoothstep(1.00, 1.03, repos.y));
	float peau = zone_p * smoothstep(0.02, 0.10, (c.r - c.b) / max(l, 0.02) * 0.5) * (1.0 - vernis);
	c = mix(c, vec3(l), terne * (1.0 - peau * 0.45));
	c *= teinte;
	c = c / (1.0 + max(l - 0.18, 0.0) * 1.6); // les blancs trop purs deviennent du tissu sale
	c *= mix(vec3(1.0), vec3(0.80, 0.86, 0.80), peau); // teint malade
	c = mix(c, c * vec3(1.05, 0.72, 0.74), peau * smoothstep(0.55, 0.8, b2.g) * 0.7); // marbrures
	// boue : jambes, genoux, mains, plus des plaques
	float haut = repos.y + (b1.r - 0.5) * 0.7;
	float boue = (1.0 - smoothstep(0.02, 0.62, haut)) * 0.95;
	boue = max(boue, smoothstep(0.60, 0.80, b1.r + b2.g * 0.18) * 0.55);
	boue = clamp(boue * sale * smoothstep(0.25, 0.75, b2.r * 0.6 + b2.g * 0.6) * 1.35, 0.0, 0.93) * (1.0 - peau * 0.55);
	c = mix(c, vec3(0.060, 0.043, 0.028) * (0.7 + b2.g * 0.8), boue);
	// eau : tissu assombri, reflets par plaques et en coulures
	float eau = humide * smoothstep(0.30, 0.66, b1.a * 0.5 + coul.g * 0.45 + 0.12 + max(repos_n.y, 0.0) * 0.25);
	c *= 1.0 - eau * 0.42 * (1.0 - peau) * (1.0 - vernis * 0.7);
	// micro-relief : pores sur la peau, trame sur les vêtements ; s'efface entre 2,5 et 4,5 m
	vec4 grain = texture(bruit, UV * 14.0);
	float dens = repos.y > 1.47 ? uv_tete : uv_corps;
	vec2 uvm = UV / dens; vec2 gx = dFdx(UV) / dens; vec2 gy = dFdy(UV) / dens; // en mètres
	float pres = 1.0 - smoothstep(2.5, 4.5, length(VERTEX));
	vec3 dp = vec3(0.5); vec3 dt = vec3(0.5); float taches_p = 0.5;
	if (pres > 0.0) {
		dp = mix(dp, textureGrad(detail_peau, uvm / 0.06, gx / 0.06, gy / 0.06).rgb, pres);
		dt = mix(dt, textureGrad(detail_tissu, uvm / 0.04, gx / 0.04, gy / 0.04).rgb, pres);
	}
	taches_p = textureGrad(bruit, uvm * 9.0, gx * 9.0, gy * 9.0).r * 0.6 + textureGrad(bruit, uvm * 31.0, gx * 31.0, gy * 31.0).g * 0.4;
	// peau morte : mate, livide, tachée ; crasse au creux des sillons
	c *= mix(1.0, 0.62 + dp.b * 0.62, peau * 0.75);
	c = mix(c, c * mix(vec3(0.62, 0.50, 0.50), vec3(1.10, 1.10, 1.02), smoothstep(0.30, 0.66, taches_p)), peau * 0.75);
	c *= mix(1.0, 0.66 + dt.b * 0.55, (1.0 - peau) * (1.0 - vernis * 0.7) * (1.0 - boue * 0.5));
	float rug = mix(0.97, 0.66, eau * eau);
	float moite = smoothstep(0.62, 0.80, b1.a * 0.6 + b2.r * 0.4); // rares plaques encore moites
	rug = mix(rug, mix(0.86, 0.58, moite * humide) + (0.5 - dp.b) * 0.16 + (0.5 - taches_p) * 0.20, peau);
	float tete = smoothstep(1.50, 1.56, repos.y);
	rug = mix(rug, 0.80, tete * (1.0 - peau) * (1.0 - vernis)); // cheveux
	rug = mix(rug, mix(0.74, 0.40, eau * eau), vernis);
	rug = mix(rug, mix(0.88, 0.45, humide * smoothstep(0.4, 0.7, b1.a)), boue);
	rug += (b2.g - 0.5) * 0.14 + (grain.g - 0.5) * 0.30 + (l - 0.25) * 0.12;
	rug = mix(rug, 0.34 + (0.5 - grain.g) * 0.25, plaie_t * (1.0 - boue) * 0.85);
	c *= 0.90 + grain.g * 0.20;
	// sang : plaie sombre, auréole imbibée, coulures vers le bas
	float sang = 0.0; float plaie = 0.0;
	for (int i = 0; i < nb_taches; i++) {
		vec3 d = repos - taches[i].xyz; float r = taches[i].w;
		float n = (b2.g - 0.5) * 1.1 + (b1.r - 0.5) * 0.5;
		float q = length(d) / r;
		sang = max(sang, 1.0 - smoothstep(0.75, 1.0, q + n));
		float bas = clamp(-d.y / (r * 5.5), 0.0, 1.0);
		float lat = length(d.xz) / r;
		float goutte = (1.0 - smoothstep(0.45, 0.72, lat + (coul.g - 0.45) * 2.2 + bas * 0.35)) * step(d.y, 0.0) * (1.0 - smoothstep(0.7, 1.0, bas + (b1.r - 0.5) * 0.6));
		sang = max(sang, goutte * 0.92);
		plaie = max(plaie, 1.0 - smoothstep(0.10, 0.17, q + (b2.g - 0.5) * 0.10));
	}
	vec3 csang = mix(vec3(0.115, 0.006, 0.005), vec3(0.036, 0.004, 0.003), clamp(sang * 0.5 + sechage * 0.6 + b2.r * 0.3, 0.0, 1.0));
	c = mix(c, csang, sang * 0.93);
	c = mix(c, vec3(0.010, 0.0015, 0.001), plaie);
	rug = mix(rug, mix(0.20, 0.55, sechage), sang * 0.9);
	vec3 nm = texture(relief, UV).rgb;
	float couvert = (1.0 - boue * 0.6) * (1.0 - sang * 0.7);
	nm.xy += ((dp.xy - 0.5) * peau * 0.75 + (dt.xy - 0.5) * (1.0 - peau) * (1.0 - tete * 0.8) * mix(0.75, 0.35, vernis)) * couvert;
	NORMAL_MAP = nm;
	NORMAL_MAP_DEPTH = mix(1.0, 0.75, eau * (1.0 - peau));
	// yeux : voilés, humides, léger reflet qui les rend lisibles dans l'ombre
	float dg = length((repos.xy - oeil_g.xy) * vec2(1.0, 1.75)); float dd = length((repos.xy - oeil_d.xy) * vec2(1.0, 1.75));
	float o = min(dg, dd) / oeil_r + step(0.0, repos.z) * 9.0;
	float globe = 1.0 - smoothstep(0.65, 1.05, o);
	float iris = 1.0 - smoothstep(0.36, 0.52, o);
	float pup = 1.0 - smoothstep(0.10, 0.20, o);
	vec3 oeil = texture(couleur, UV).rgb;
	c = mix(c, mix(oeil * 0.75, vec3(0.40, 0.42, 0.36), iris * 0.6), globe * 0.9);
	c *= 1.0 - pup * 0.85;
	rug = mix(rug, 0.09, globe);
	NORMAL_MAP_DEPTH *= 1.0 - globe * 0.8;
	EMISSION = vec3(0.55, 0.60, 0.42) * iris * (1.0 - pup) * pow(clamp(dot(NORMAL, VIEW), 0.0, 1.0), 2.0) * 0.12 * regard;
	ALBEDO = c;
	ROUGHNESS = clamp(rug, 0.07, 1.0);
	SPECULAR = max(mix(mix(0.30, 0.45, eau * (1.0 - peau)), 0.5, max(sang, plaie_t)), globe * 0.6);
	SSS_STRENGTH = peau * (1.0 - sang) * (1.0 - boue) * 0.04;
	AO = mix(1.0, 0.8, boue); AO_LIGHT_AFFECT = 0.3;
}
