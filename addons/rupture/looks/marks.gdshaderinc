// What bullet marks on solid things and in glass share.
uniform sampler2D sheet : filter_linear_mipmap_anisotropic, repeat_disable;	// the colour (half is unchanged), and how much of it
uniform sampler2D hollows : hint_normal, filter_linear_mipmap_anisotropic, repeat_disable;
uniform float depth : hint_range(0.0, 2.0) = 1.0;	// how deep the hollows look

void vertex() {
	VERTEX = (MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;
	// (A hair nearer to the eye than the surface it lies on, which is cut into other triangles. Without perspective: only nearer.)
	if (PROJECTION_MATRIX[3][3] == 0.0) VERTEX *= 0.9988; else VERTEX.z *= 0.9988;
	NORMAL = normalize(MODELVIEW_NORMAL_MATRIX * NORMAL);
	TANGENT = normalize(mat3(MODELVIEW_MATRIX) * TANGENT);
	BINORMAL = normalize(MODELVIEW_NORMAL_MATRIX * BINORMAL);
}
