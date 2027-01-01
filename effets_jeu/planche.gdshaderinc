// lecture d'une planche animée 8x8 avec fondu entre deux images, et fondu doux contre le décor
uniform sampler2D profondeur : hint_depth_texture, repeat_disable, filter_nearest;
vec4 image8(sampler2D t, vec2 uv, float i, float l) { i = mod(floor(i), 64.); vec2 c = vec2(mod(i, 8.), floor(i / 8.)); float b = .004 * exp2(l); vec2 u = clamp(uv, vec2(b), vec2(1. - b)); return textureLod(t, (c + u) / 8., l); }
float niveau(vec2 uv) { vec2 a = dFdx(uv) * 256., b = dFdy(uv) * 256.; return clamp(.5 * log2(max(dot(a, a), dot(b, b)) + 1e-6), 0., 4.); }
float doux(vec2 su, mat4 ip, float z, float d) { float p = textureLod(profondeur, su, 0.).r; vec4 q = ip * vec4(su * 2. - 1., p, 1.); return clamp((z - q.z / q.w) / d, 0., 1.); }
