// A puff of dust: a square that faces the eye, shaded as if it were a ball, and soft where it meets something solid.
shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, diffuse_lambert_wrap, specular_disabled, skip_vertex_transform, vertex_lighting;

uniform sampler2D puffs : filter_linear_mipmap, repeat_disable;
uniform sampler2D depth_texture : hint_depth_texture, filter_nearest, repeat_disable;
varying flat vec4 tint;
varying flat vec2 which;
varying flat vec2 turned;
varying flat float thick;

void vertex() {
	float seed = MODEL_MATRIX[1][0];
	float size = MODEL_MATRIX[0][0];
	turned = vec2(cos(seed * 6.2832), sin(seed * 6.2832));
	which = vec2(floor(fract(seed * 7.0) * 2.0), floor(fract(seed * 13.0) * 2.0)) * 0.5;
	thick = max(size * 0.4, 0.05);
	vec4 middle = VIEW_MATRIX * vec4(MODEL_MATRIX[3].xyz, 1.0);
	// (Right in front of the eye it fades: a puff there would fill the whole screen.)
	tint = vec4(pow(COLOR.rgb, vec3(2.2)), COLOR.a * smoothstep(0.5, 2.5, -middle.z));
	NORMAL = normalize(vec3(UV.x * 2.0 - 1.0, 1.0 - UV.y * 2.0, 0.9));
	VERTEX = middle.xyz + vec3(VERTEX.xy * size, 0.0);
}

void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	vec2 at = vec2(p.x * turned.x - p.y * turned.y, p.x * turned.y + p.y * turned.x);
	if (dot(at, at) >= 1.0) discard;
	vec4 behind = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, texture(depth_texture, SCREEN_UV).r, 1.0);
	float room = VERTEX.z - behind.z / behind.w;
	NORMAL = normalize(vec3(p.x, -p.y, 0.9));
	ALBEDO = tint.rgb;
	ROUGHNESS = 1.0;
	ALPHA = tint.a * texture(puffs, which + (at * 0.48 + 0.5) * 0.5).r * clamp(room / thick, 0.0, 1.0);
}
