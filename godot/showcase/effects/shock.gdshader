shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled, blend_mix;

// The front of a shockwave: air so dense that what is behind it is bent, seen only where one looks along it.
uniform float share : hint_range(0.0, 1.0) = 1.0;
uniform sampler2D behind : hint_screen_texture, repeat_disable, filter_linear;

void fragment() {
	float rim = pow(1.0 - abs(dot(normalize(NORMAL), VIEW)), 3.0);
	float edge = smoothstep(0.0, 0.25, rim) * smoothstep(1.0, 0.9, rim);
	vec2 bent = SCREEN_UV - normalize(NORMAL).xy * edge * 0.035 * share;
	ALBEDO = texture(behind, bent).rgb + vec3(0.09, 0.085, 0.08) * rim * share;
	ALPHA = clamp(edge * 2.0, 0.0, 1.0) * share;
}
