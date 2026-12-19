// Stylised water: a teal body that gets deeper and less transparent away from the shore, a soft foam line where it
// meets the ground, moving ripples and a few sparkles in the sun. How deep it is comes from the ground under it (the
// heightfield's heights in ground_tex, kept by Terrain.cs), not from the depth buffer, and the ground shows through
// shallow water by blending, not by reading the screen: drawing it needs no copy of the screen or of the depth. (So
// what stands in the water and is not the ground, a bridge's piers, reeds, someone wading, gets no ring of foam.)
shader_type spatial;
render_mode specular_disabled, cull_disabled, depth_draw_always;

global uniform float hw_night;

// the ground's height at each heightfield sample, less ground_map.w (filtered: a half float per sample)
uniform sampler2D ground_tex : filter_linear, repeat_disable;
// the first sample's world x and z, the spacing of the samples, the height the texture's values are measured from
uniform vec4 ground_map = vec4(0.0, 0.0, 2.0, 0.0);
// 0 or more: water of its own over flat ground (a pool in a gallery), this deep everywhere
uniform float fixed_depth = -1.0;
uniform sampler2D noise_tex : hint_default_white, filter_linear_mipmap, repeat_enable;
uniform vec3 shallow : source_color = vec3(0.45, 0.85, 0.86);
uniform vec3 deep : source_color = vec3(0.13, 0.47, 0.66);
uniform vec2 flow = vec2(0.0, 0.0);

varying vec3 world_pos;

void vertex() {
	world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	float wave = sin(world_pos.x * 0.35 + TIME * 1.3) * 0.03 + cos(world_pos.z * 0.29 + TIME * 1.1) * 0.03;
	VERTEX.y += wave;
	world_pos.y += wave;
}

// how deep the water is under this point (past the heightfield's edge: deep sea)
float depth_here() {
	if (fixed_depth >= 0.0) return fixed_depth;
	vec2 uv = ((world_pos.xz - ground_map.xy) / ground_map.z + 0.5) / vec2(textureSize(ground_tex, 0));
	if (uv.x < 0.0 || uv.y < 0.0 || uv.x > 1.0 || uv.y > 1.0) return 30.0;
	return world_pos.y - (texture(ground_tex, uv).r + ground_map.w);
}

void fragment() {
	// how far the eye looks through the water to the ground: the depth, longer the more slanting the look (from afar,
	// looking along it, even a shallow stream is blue, as it was when this came from the depth buffer)
	vec3 to_eye = normalize(INV_VIEW_MATRIX[3].xyz - world_pos);
	float depth = depth_here();
	// (over dry ground the ground hides the water anyway; from afar, where the ground is drawn coarser and can dip
	// under the sheet, nothing shows through)
	if (depth < -0.05) discard;
	float thickness = max(depth, 0.0) / max(abs(to_eye.y), 0.03);

	vec2 uv1 = world_pos.xz / 9.0 + vec2(TIME * 0.02, TIME * 0.013) + flow * TIME;
	vec2 uv2 = world_pos.xz / 5.0 - vec2(TIME * 0.017, -TIME * 0.021) + flow * TIME * 1.3;
	float n = texture(noise_tex, uv1).r * 0.6 + texture(noise_tex, uv2).r * 0.4;

	float d = clamp(thickness / 2.2, 0.0, 1.0);
	vec3 col = mix(shallow, deep, d);
	// ripples: soft bright bands
	float rip = smoothstep(0.88, 0.95, n);
	col += vec3(0.12) * rip;
	// foam along the shore
	float foam = 1.0 - smoothstep(0.0, 0.35 + n * 0.25, thickness);
	col = mix(col, vec3(0.97, 0.99, 1.0), foam * 0.85);

	// the ground shows through shallow water
	float clarity = (1.0 - d) * 0.55 * (1.0 - foam);
	ALBEDO = col;
	ALPHA = 1.0 - clarity;
	ROUGHNESS = 1.0;
	float sparkle = smoothstep(0.955, 0.985, n) * (1.0 - hw_night);
	EMISSION = vec3(0.6) * sparkle + ALBEDO * 0.05;
	NORMAL = normalize(NORMAL + vec3((n - 0.85) * 0.15, 0.0, 0.0));
}

void light() {
	float ndl = dot(NORMAL, LIGHT);
	DIFFUSE_LIGHT += LIGHT_COLOR / PI * ATTENUATION * smoothstep(-0.3, 0.4, ndl);
}
