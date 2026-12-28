// Cracks in what is solid: they darken what is there. (Black laid over it does so in every renderer. Multiplied it would not.)
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled, skip_vertex_transform;

#include "cracks.gdshaderinc"

uniform float dark : hint_range(0.0, 1.0) = 0.85;	// how dark a crack is

void fragment() {
	ALBEDO = vec3(0.0);
	ALPHA = covered() * dark;
#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
	ALPHA = 1.0 - pow(1.0 - ALPHA, 1.0 / 2.2);	// (it mixes the colours as they are shown)
#endif
}
