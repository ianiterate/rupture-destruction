// What cracks in solid things and in glass share: ribbons along the lines a thing will break on. The two corners of each step
// lie on the line itself and are drawn apart here, so that a hairline stays a line on the screen and fades with distance
// instead of flickering. UV is half the crack's width and how far along it is, m; TANGENT the way across it.
uniform float ragged : hint_range(0.0, 1.0) = 0.6;	// how ragged its edges are
varying vec4 crack;	// how far to the side, m; half its width, m; how far along, m; the size of a pixel, m
varying vec3 faces;

void vertex() {
	vec3 at = (MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;
	bool deep = PROJECTION_MATRIX[3][3] == 0.0;	// (with perspective)
	float side = sign(dot(cross(NORMAL, TANGENT), BINORMAL));
	faces = normalize(MODELVIEW_NORMAL_MATRIX * NORMAL);
	float pixel = 2.0 * (deep ? abs(at.z) : 1.0) / (abs(PROJECTION_MATRIX[1][1]) * VIEWPORT_SIZE.y);
	// Never narrower than a pixel or so, and a pixel more on each side for a soft edge.
	float drawn = max(UV.x, pixel * 0.6) + pixel;
#ifndef IN_GLASS
	// (One on the far side of a plate has no width at all: a hair nearer to the eye it could show through a thin one.)
	if (dot(faces, deep ? normalize(-at) : vec3(0.0, 0.0, 1.0)) < -0.2) drawn = 0.0;
#endif
	at += normalize(mat3(MODELVIEW_MATRIX) * TANGENT) * (side * drawn);
	// (A hair nearer to the eye than the surface it lies on.)
	if (deep) at *= 0.9988; else at.z *= 0.9988;
	VERTEX = at;
	NORMAL = faces;
	crack = vec4(side * drawn, UV.x, UV.y, pixel);
}

float chance(float n) {
	return fract(sin(n * 12.9898) * 43758.5453);
}

// A line that goes up and down at random, from 0 to 1.
float rough(float x) {
	float i = floor(x), t = fract(x);
	return mix(chance(i), chance(i + 1.0), t * t * (3.0 - 2.0 * t));
}

// How much of a pixel the crack covers.
float covered() {
	float pixel = max(crack.w, 1e-5);
	// Each edge has its own notches; from afar they are too small to see.
	float near = clamp(0.01 / pixel, 0.0, 1.0);
	float edge = rough(crack.z * 90.0 + (crack.x > 0.0 ? 0.0 : 57.3)) * 0.6 + rough(crack.z * 260.0 + (crack.x > 0.0 ? 31.7 : 0.0)) * 0.4;
	float width = crack.y * mix(1.0, 0.35 + 0.95 * edge, ragged * near);
	float shown = max(width, pixel * 0.6);
	return clamp((shown - abs(crack.x)) / pixel + 0.5, 0.0, 1.0) * sqrt(clamp(width / shown, 0.0, 1.0));
}
