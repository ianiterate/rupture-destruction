shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;

// A funnel of dust: streaks that climb as they go round, thin at its edges and at both ends.
uniform float share : hint_range(0.0, 1.0) = 0.0;
uniform float spin = 1.0;
uniform vec3 tint : source_color = vec3(0.72, 0.66, 0.58);
uniform sampler2D noise : repeat_enable, filter_linear_mipmap;

// How high up the funnel, 0 to 1. (The side of a cylinder has only the upper half of the picture.)
float height(float v) {
	return 1.0 - 2.0 * v;
}

void vertex() {
	float up = height(UV.y);
	// (Narrow at the foot, and it sways.)
	float wide = mix(0.16, 1.0, pow(max(up, 0.0), 1.6));
	VERTEX.xz *= wide;
	VERTEX.x += sin(TIME * 1.7 + up * 5.0) * 0.07 * up;
	VERTEX.z += cos(TIME * 1.3 + up * 4.0) * 0.07 * up;
}

void fragment() {
	float up = height(UV.y);
	float round_ = UV.x - TIME * 0.55 * spin;
	float streaks = texture(noise, vec2(round_ * 2.0 + up * 0.9, up * 0.45 - TIME * 0.12)).r;
	float fine = texture(noise, vec2(round_ * 5.0 + up * 2.0, up * 1.6 - TIME * 0.3)).r;
	float dust = smoothstep(0.34, 0.82, streaks * 0.7 + fine * 0.42);
	float side = abs(dot(NORMAL, VIEW));
	ALBEDO = tint * (0.35 + 0.65 * fine);
	ALPHA = dust * smoothstep(0.0, 0.55, side) * smoothstep(0.0, 0.08, up) * smoothstep(1.0, 0.6, up) * 0.75 * share;
}
