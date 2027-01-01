shader_type spatial;
render_mode cull_disabled, depth_draw_never, shadows_disabled, specular_disabled;
#include "commun.gdshaderinc"
uniform vec4 teinte : source_color = vec4(.5, .47, .44, .16);
varying float vie; varying float gr;
void vertex() { MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0] * length(MODEL_MATRIX[0].xyz), INV_VIEW_MATRIX[1] * length(MODEL_MATRIX[0].xyz), INV_VIEW_MATRIX[2], MODEL_MATRIX[3]); vie = INSTANCE_CUSTOM.y; gr = INSTANCE_CUSTOM.x; }
void fragment() { vec2 u = UV * 2. - 1.; float n = fbm(UV * 2.6 + gr * 9. + vec2(0., vie * 1.5)); float a = smoothstep(1., .1, length(u)) * smoothstep(.25, .8, n + .15); ALBEDO = teinte.rgb; ALPHA = a * teinte.a * smoothstep(0., .15, vie) * (1. - vie); BACKLIGHT = vec3(.5); }
