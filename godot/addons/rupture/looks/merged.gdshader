// Parts of many shapes in one draw, looking like a standard material. The mesh that is drawn has no shape: where its corners are
// is looked up in a picture (see MergedPool.cs, and MergedGroup.cs for what INSTANCE_CUSTOM holds).
shader_type spatial;
uniform sampler2D pool : filter_nearest, repeat_disable;
uniform sampler2D tints : filter_nearest, repeat_disable;     // each corner's own colour
uniform int tinted = 0;        // 1: it shows them; 2: and they are written as a screen shows them
uniform vec4 colour : source_color = vec4(1.0);
uniform sampler2D colours : source_color, filter_linear_mipmap_anisotropic, repeat_enable, hint_default_white;
uniform sampler2D bumps : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform float bump = 0.0;
uniform float rough = 0.8;
uniform float metal = 0.0;
uniform float shine = 0.5;
uniform sampler2D roughs : filter_linear_mipmap_anisotropic, repeat_enable, hint_default_white;
uniform vec4 rough_of = vec4(1.0, 0.0, 0.0, 0.0);      // which channel of it
uniform sampler2D opens : filter_linear_mipmap_anisotropic, repeat_enable, hint_default_white;
uniform vec4 open_of = vec4(1.0, 0.0, 0.0, 0.0);
uniform float open_light = 0.0;
uniform sampler2D heights : filter_linear_mipmap_anisotropic, repeat_enable, hint_default_white;
uniform float deep = 0.0;      // m from the highest to the lowest of it
uniform vec2 layers = vec2(5.0, 14.0);      // steps seen head on, and from aside
uniform vec2 tiles = vec2(1.0);
uniform vec2 shift = vec2(0.0);

void vertex() {
	// Corners past the last one all fall on the first: nothing is drawn of them.
	int corner = float(VERTEX_ID) < INSTANCE_CUSTOM.y ? VERTEX_ID : 0;
	// A mirrored part is wound the other way round.
	if (INSTANCE_CUSTOM.z > 0.5 && corner % 3 != 0) { corner += corner % 3 == 1 ? 1 : -1; }
	corner += int(INSTANCE_CUSTOM.w) * 2048 + int(INSTANCE_CUSTOM.x);
	int dot_ = corner * 2;
	ivec2 at = ivec2(dot_ % 4096, dot_ / 4096);
	vec4 a = texelFetch(pool, at, 0);
	vec4 b = texelFetch(pool, at + ivec2(1, 0), 0);
	VERTEX = a.xyz;
	NORMAL = b.xyz;
	COLOR = tinted > 0 ? texelFetch(tints, ivec2(corner % 4096, corner / 4096), 0) : vec4(1.0);
	if (tinted > 1 && !OUTPUT_IS_SRGB) {
		COLOR.rgb = mix(pow((COLOR.rgb + vec3(0.055)) / 1.055, vec3(2.4)), COLOR.rgb / 12.92, lessThan(COLOR.rgb, vec3(0.04045)));
	}
	UV = vec2(a.w, b.w) * tiles + shift;
}

// Where the line of sight meets what lies behind the surface: a move over the picture.
vec2 sunk(vec2 at, vec3 sight, vec3 n, vec3 u, vec3 v) {
	float facing = max(-dot(sight, n), 0.1);
	vec3 aside = sight / facing + n;
	vec2 whole = vec2(dot(aside, u), dot(aside, v)) * deep, gx = dFdx(at), gy = dFdy(at);
	// (Not where all of it is less than a pixel.)
	if (dot(whole, whole) < 0.1 * max(dot(gx, gx), dot(gy, gy))) { return at; }
	float count = ceil(mix(layers.y, layers.x, facing)), part = 1.0 / count, down = 0.0, before = 0.0;
	float there = 1.0 - textureGrad(heights, at, gx, gy).r;
	for (int i = 0; i < 32 && down < there; i++) {
		before = there - down;
		down += part;
		there = 1.0 - textureGrad(heights, at + whole * down, gx, gy).r;
	}
	float after = down - there;
	return at + whole * max(0.0, down - part * after / max(after + before, 1e-4));
}

void fragment() {
	vec2 at = UV;
	vec3 t = vec3(0.0), b = vec3(0.0), n = normalize(NORMAL);
	float most = 0.0;
	if (bump > 0.0 || deep > 0.0) {
		// Which way the picture runs over the surface is read from the surface itself.
		vec3 px = dFdx(VERTEX), py = dFdy(VERTEX);
		vec2 ux = dFdx(UV), uy = dFdy(UV);
		vec3 across = cross(py, n), along = cross(n, px);
		t = across * ux.x + along * uy.x;
		b = across * ux.y + along * uy.y;
		most = max(dot(t, t), dot(b, b));
		float size = dot(px, across);
		if (deep > 0.0 && most > 0.0 && abs(size) > 0.0) { at = sunk(UV, normalize(VERTEX), n, t / size, b / size); }
	}
	ALBEDO = colour.rgb * texture(colours, at).rgb * COLOR.rgb;
	ROUGHNESS = rough * dot(texture(roughs, at), rough_of);
	METALLIC = metal;
	SPECULAR = shine;
	AO = dot(texture(opens, at), open_of);
	AO_LIGHT_AFFECT = open_light;
	if (bump > 0.0 && most > 0.0) {
		vec3 m = texture(bumps, at).xyz * 2.0 - 1.0;
		m.xy *= bump;
		m.z = sqrt(max(0.0, 1.0 - dot(m.xy, m.xy)));
		NORMAL = normalize((t * m.x - b * m.y) * inversesqrt(most) + n * m.z);
	}
}
