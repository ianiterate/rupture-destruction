// Bullet marks in glass: a picture of their own, seen from both sides.
shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, skip_vertex_transform;

#include "marks.gdshaderinc"

void fragment() {
	vec2 place = vec2(UV.x, 1.0 - UV.y);
	vec4 mark = texture(sheet, place);
	ALBEDO = mark.rgb;
	ALPHA = mark.a;
	NORMAL_MAP = texture(hollows, place).xyz;
	NORMAL_MAP_DEPTH = depth;
	ROUGHNESS = 0.6;
	BACKLIGHT = vec3(0.5);
}
