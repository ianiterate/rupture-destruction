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

void fragment() {
	ALBEDO = colour.rgb * texture(colours, UV).rgb * COLOR.rgb;
	ROUGHNESS = rough;
	METALLIC = metal;
	SPECULAR = shine;
	if (bump > 0.0) {
		// Which way the picture runs over the surface is read from the surface itself.
		vec3 px = dFdx(VERTEX), py = dFdy(VERTEX);
		vec2 ux = dFdx(UV), uy = dFdy(UV);
		vec3 n = normalize(NORMAL), across = cross(py, n), along = cross(n, px);
		vec3 t = across * ux.x + along * uy.x, b = across * ux.y + along * uy.y;
		float most = max(dot(t, t), dot(b, b));
		if (most > 0.0) {
			vec3 m = texture(bumps, UV).xyz * 2.0 - 1.0;
			m.xy *= bump;
			m.z = sqrt(max(0.0, 1.0 - dot(m.xy, m.xy)));
			NORMAL = normalize((t * m.x - b * m.y) * inversesqrt(most) + n * m.z);
		}
	}
}
