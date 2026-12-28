// Bullet marks on what is solid: the picture says by how much the surface gets darker or brighter, and the hollows in it catch
// the light. What is under it is multiplied, so its own colour, light, shadow and fog stay in it.
shader_type spatial;
#if CURRENT_RENDERER == RENDERER_FORWARD_PLUS
render_mode unshaded, blend_mul, depth_draw_never, cull_back, shadows_disabled, fog_disabled, skip_vertex_transform;
#elif CURRENT_RENDERER == RENDERER_MOBILE
// (It cannot multiply by more than 1, and keeps halves. Black is laid over what gets darker, and a little light in a pale grey
// put on what gets brighter.)
render_mode blend_premul_alpha, specular_disabled, depth_draw_never, cull_back, fog_disabled, skip_vertex_transform;
#define PALE 0.25
#else
// (Compatibility puts what it multiplies by through the scene's tone curve, but black stays black: there a mark only darkens.)
render_mode unshaded, blend_mix, depth_draw_never, cull_back, shadows_disabled, fog_disabled, skip_vertex_transform;
#endif

#include "marks.gdshaderinc"

uniform vec4 sun = vec4(0.0, 1.0, 0.0, 0.35);	// the way the light comes from, in the world, and its share

// How much light a surface gets that faces this way: some from all round, more from above, the rest from the sun.
float lit(vec3 way, vec3 above, vec3 from) {
	return 0.30 + 0.12 * dot(way, above) + sun.w * clamp(dot(way, from), 0.0, 1.0);
}

void fragment() {
	// (A whole number added to its place in the sheet says on how many other marks it lies.)
	float under = max(ceil(UV.x) - 1.0, 0.0);
	vec2 place = vec2(UV.x - under, 1.0 - UV.y), wide = dFdx(UV), high = dFdy(UV);
	wide.y = -wide.y;
	high.y = -high.y;
	vec3 slope;
	slope.xy = textureGrad(hollows, place, wide, high).xy * 2.0 - 1.0;
	slope.z = sqrt(max(1.0 - dot(slope.xy, slope.xy), 0.0));
	slope.xy *= depth;
	vec3 level = normalize(NORMAL);
	vec3 way = normalize(TANGENT * slope.x + BINORMAL * slope.y + level * slope.z);
	mat3 turn = mat3(VIEW_MATRIX);
	vec3 above = turn[1], from = turn * sun.xyz;
	float light = clamp(lit(way, above, from) / max(lit(level, above, from), 0.2), 0.35, 1.8);
	// (What is under it may be a mark that caught the light too: without this a dozen on one spot would glow, with a black edge.)
	float less = pow(0.25, under);
	vec3 times = textureGrad(sheet, place, wide, high).rgb * 2.0 * (1.0 + (light - 1.0) * less);
	times = min(times, 1.0 + (times - 1.0) * less);
#if CURRENT_RENDERER == RENDERER_FORWARD_PLUS
	ALBEDO = times;
#else
	float darker = clamp(dot(times, vec3(0.2126, 0.7152, 0.0722)), 0.0, 1.0);
#if CURRENT_RENDERER == RENDERER_MOBILE
	ALBEDO = max(times - 1.0, vec3(0.0)) * PALE;
	ROUGHNESS = 1.0;
	SPECULAR = 0.0;	// (or the sky would shine in what did not change)
#else
	ALBEDO = vec3(0.0);
	darker = pow(darker, 1.0 / 2.2);	// (it mixes colours as they are shown)
#endif
	ALPHA = 1.0 - darker;
#endif
}
