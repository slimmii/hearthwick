// Stylised water: a teal body that gets deeper and less transparent away from the shore, a soft foam line where it
// meets the ground (scene depth), moving ripples and a few sparkles in the sun.
shader_type spatial;
render_mode specular_disabled, cull_disabled, depth_draw_always;

global uniform float hw_night;

uniform sampler2D depth_tex : hint_depth_texture, filter_linear;
uniform sampler2D screen_tex : hint_screen_texture, filter_linear_mipmap;
uniform sampler2D noise_tex : hint_default_white, filter_linear_mipmap, repeat_enable;
uniform vec3 shallow : source_color = vec3(0.45, 0.85, 0.86);
uniform vec3 deep : source_color = vec3(0.13, 0.47, 0.66);
uniform vec2 flow = vec2(0.0, 0.0);

varying vec3 world_pos;

void vertex() {
	world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	VERTEX.y += sin(world_pos.x * 0.35 + TIME * 1.3) * 0.03 + cos(world_pos.z * 0.29 + TIME * 1.1) * 0.03;
}

void fragment() {
	float depth = texture(depth_tex, SCREEN_UV).r;
	vec4 ndc = vec4(SCREEN_UV * 2.0 - 1.0, depth, 1.0);
	vec4 view = INV_PROJECTION_MATRIX * ndc;
	view.xyz /= view.w;
	float scene_dist = -view.z;
	float water_dist = -VERTEX.z;
	float thickness = max(scene_dist - water_dist, 0.0);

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

	// see the ground through shallow water
	vec3 behind = texture(screen_tex, SCREEN_UV + (n - 0.85) * 0.01).rgb;
	float clarity = (1.0 - d) * 0.55 * (1.0 - foam);
	ALBEDO = mix(col, behind, clarity);
	ALPHA = 1.0;
	ROUGHNESS = 1.0;
	float sparkle = smoothstep(0.955, 0.985, n) * (1.0 - hw_night);
	EMISSION = vec3(0.6) * sparkle + ALBEDO * 0.05;
	NORMAL = normalize(NORMAL + vec3((n - 0.85) * 0.15, 0.0, 0.0));
}

void light() {
	float ndl = dot(NORMAL, LIGHT);
	DIFFUSE_LIGHT += LIGHT_COLOR / PI * ATTENUATION * smoothstep(-0.3, 0.4, ndl);
}
