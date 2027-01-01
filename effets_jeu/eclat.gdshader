shader_type spatial;
// goutte d'eau étirée, éclairée, presque transparente
render_mode skip_vertex_transform, blend_mix, cull_disabled, depth_draw_never, shadows_disabled;
varying float vie;
void vertex() { vec3 o = (VIEW_MATRIX * vec4(MODEL_MATRIX[3].xyz, 1.)).xyz, a = (VIEW_MATRIX * vec4(MODEL_MATRIX[1].xyz, 0.)).xyz; vec3 s = normalize(cross(a, o)) * length(MODEL_MATRIX[0].xyz); VERTEX = o + a * VERTEX.y + s * VERTEX.x; POSITION = PROJECTION_MATRIX * vec4(VERTEX, 1.); NORMAL = vec3(0., 0., 1.); vie = INSTANCE_CUSTOM.y; }
void fragment() { vec2 u = UV * 2. - 1.; float r = dot(u, u); NORMAL = normalize(vec3(u.x, -u.y, sqrt(max(1. - r, 0.)) + .15)); ALBEDO = vec3(.62, .68, .70); ROUGHNESS = .08; SPECULAR = .6; ALPHA = (.30 + .5 * smoothstep(.2, .8, r)) * (1. - smoothstep(.75, 1., r)) * (1. - smoothstep(.7, 1., vie)); BACKLIGHT = vec3(.5); }
