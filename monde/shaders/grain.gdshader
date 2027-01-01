shader_type spatial;
render_mode unshaded, fog_disabled, blend_add, cull_disabled, depth_draw_never, shadows_disabled;
#include "commun.gdshaderinc"
uniform bool eclaire = false; // poussière : éclairée par le jour
uniform vec4 teinte : source_color = vec4(1., .8, .5, 1.); uniform float force = 1.; uniform bool clignote = false;
varying float a;
void vertex() {
	MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0] * length(MODEL_MATRIX[0].xyz), INV_VIEW_MATRIX[1] * length(MODEL_MATRIX[0].xyz), INV_VIEW_MATRIX[2], MODEL_MATRIX[3]);
	float v = INSTANCE_CUSTOM.y, d = length((MODELVIEW_MATRIX * vec4(0., 0., 0., 1.)).xyz); a = smoothstep(0., .2, v) * smoothstep(1., .75, v) * smoothstep(.4, 1.2, d);
	if (eclaire) a *= bh_clarte.g * (1. - bh_pluie);
	if (clignote) a *= pow(.5 + .5 * sin(TIME * 2.1 + INSTANCE_CUSTOM.x * 6.28), 3.);
}
void fragment() { float r = length(UV * 2. - 1.); ALBEDO = teinte.rgb * force * a * (exp(-r * r * 7.) * smoothstep(1., .7, r)); }
