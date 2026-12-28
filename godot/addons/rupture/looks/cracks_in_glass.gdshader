// Cracks in glass: they catch the light.
shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, skip_vertex_transform;

#define IN_GLASS
#include "cracks.gdshaderinc"

void fragment() {
	vec3 towards = normalize(faces);
	NORMAL = dot(towards, VIEW) < 0.0 ? -towards : towards;
	ALBEDO = vec3(min(0.55 + 0.9 * rough(crack.z * 35.0), 1.0));
	ALPHA = covered() * 0.85;
	ROUGHNESS = 0.5;
	BACKLIGHT = vec3(0.5);
}
