// What hot things give off, over whatever they are drawn with. How hot each point is comes with the mesh (its first custom
// numbers, with the place where the point lay before it moved) or, for a piece that is equally hot all over, from "heat".
// What has melted also gets the dark crust that forms on it as it cools, with the glow in its cracks.
shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, cull_back, shadows_disabled, fog_disabled;

instance uniform float heat = 0.0;
instance uniform float strength = 1.0;
instance uniform vec3 crust = vec3(0.0);	// how much of it, how large its plates are (m), and at what it melts (degrees C)
varying float hot;
varying vec3 lay;

void vertex() {
	hot = max(heat, CUSTOM0.x);
	lay = CUSTOM0.yzw;
	// (A little nearer than what it lies on.)
	POSITION = PROJECTION_MATRIX * MODELVIEW_MATRIX * vec4(VERTEX, 1.0);
	POSITION.z += 0.0002 * POSITION.w * PROJECTION_MATRIX[3][2] / max(POSITION.w, 0.1);
}

float chance(vec3 p) {
	p = fract(p * 0.3183099 + 0.1);
	p *= 17.0;
	return fract(p.x * p.y * p.z * (p.x + p.y + p.z));
}

float noise(vec3 p) {
	vec3 i = floor(p), f = p - i;
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(mix(chance(i), chance(i + vec3(1.0, 0.0, 0.0)), f.x), mix(chance(i + vec3(0.0, 1.0, 0.0)), chance(i + vec3(1.0, 1.0, 0.0)), f.x), f.y),
			mix(mix(chance(i + vec3(0.0, 0.0, 1.0)), chance(i + vec3(1.0, 0.0, 1.0)), f.x), mix(chance(i + vec3(0.0, 1.0, 1.0)), chance(i + vec3(1.0)), f.x), f.y), f.z);
}

// The plates a crust breaks into: how far a place is from the seam round its plate, and a number of that plate's own.
vec2 plate_at(vec3 p) {
	vec3 i = floor(p), f = p - i;
	float near = 9.0, next = 9.0, own = 0.0;
	for (int k = 0; k < 27; k++) {
		vec3 cell = vec3(float(k % 3), float((k / 3) % 3), float(k / 9)) - 1.0;
		vec3 of = i + cell;
		vec3 to = cell + vec3(chance(of), chance(of + 31.7), chance(of + 71.3)) - f;
		float far = dot(to, to);
		if (far < near) {
			next = near;
			near = far;
			own = chance(of + 13.1);
		} else {
			next = min(next, far);
		}
	}
	return vec2(sqrt(next) - sqrt(near), own);
}

// What steel gives off: black to 480 degrees C, dull red at 600, cherry at 800, orange at 930, yellow from 1200, paler still as it melts.
vec3 colour_at(float t) {
	float k = max(0.0, t - 480.0) * 0.001;
	return vec3(1.9 * k * smoothstep(0.0, 0.6, k), 0.74 * k * k * k, 0.2 * k * k * k * k * k);
}

void fragment() {
	// (What glows brightly shows little of the light that falls on it.)
	float t = hot, dark = clamp((hot - 700.0) / 500.0, 0.0, 1.0) * 0.8, warm = clamp((hot - 200.0) / 300.0, 0.0, 1.0);
	float facing = clamp(dot(normalize(NORMAL), normalize(VIEW)), 0.0, 1.0);
	if (crust.x > 0.0) {
		vec3 at = lay / crust.y;
		float n = noise(at * 1.3) * 0.6 + noise(at * 3.1 + 7.0) * 0.4;
		float cooled = 1.0 - clamp((t - crust.z + 550.0) / 420.0, 0.0, 1.0);
		t += (n - 0.5) * 220.0 * crust.x;
		float plate = 0.0;
		if (cooled > 0.0) {
			// Each plate begins in its middle, some sooner than others, and grows until only the seams are open.
			vec2 one = plate_at(at + (n - 0.5) * 0.9);
			float open = 0.55 * one.y + 0.5 * (1.0 - clamp(one.x * 2.2, 0.0, 1.0)) + 0.25 * (n - 0.5);
			plate = smoothstep(0.0, 0.34, cooled * 1.45 - open) * crust.x;
		}
		t -= plate * 330.0;
		dark = max(dark * (1.0 - plate), clamp(plate * 1.3, 0.0, 1.0) * mix(0.82, 0.88, warm));
	}
	ALBEDO = colour_at(t) * mix(0.36, 1.0, facing) * strength + vec3(0.012, 0.011, 0.010) * dark;
	ALPHA = dark;
	PREMUL_ALPHA_FACTOR = 1.0;
}
