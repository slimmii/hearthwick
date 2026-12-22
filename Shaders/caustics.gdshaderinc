// Light rippling on what lies under the water (the seabed, a diver, a wreck): a web of bright lines that wobble and
// drift, two layers of it crossing. hw_sea (Diving/DivingFeature.cs): x the height of the surface the camera is under,
// y how strong (0 with the camera out of the water: nothing is drawn then), z whether a mermaid looks (0..1: the light
// reaches further down for her), w how closed the sky is (1: no sun, so next to nothing ripples).
global uniform vec4 hw_sea;

float caustic_layer(vec2 p, float t) {
	vec2 q = p + 0.9 * vec2(sin(p.y * 0.9 + t * 0.8), sin(p.x * 0.8 - t * 0.6));
	float v = sin(q.x) * sin(q.y);
	return smoothstep(0.24, 0.0, abs(v));
}

float caustics(vec2 xz, float t) {
	float a = caustic_layer(xz * 2.4 + vec2(t * 0.35, t * 0.12), t);
	float b = caustic_layer(mat2(vec2(0.8, 0.6), vec2(-0.6, 0.8)) * xz * 3.3 - vec2(t * 0.22, -t * 0.3), t * 1.3);
	return clamp(a * 0.55 + b * 0.45, 0.0, 1.0);
}

// How much rippled light falls on a point under the water (0 above it, or with the camera out of the water), facing
// up (n_up: the normal's y) at world position p.
float caustic_light(vec3 p, float n_up, float t, float night) {
	if (hw_sea.y < 0.001 || p.y > hw_sea.x - 0.05) return 0.0;
	float depth = hw_sea.x - p.y;
	float k = caustics(p.xz, t) * hw_sea.y * exp(-depth / mix(16.0, 30.0, hw_sea.z)) * smoothstep(0.0, 0.8, depth);
	return k * (1.0 - 0.85 * max(night, hw_sea.w)) * clamp(n_up * 0.8 + 0.2, 0.0, 1.0);
}

// What the water takes out of the light on its way down to a point under it (the reds first): multiply the albedo by it.
vec3 sea_tint(vec3 p) {
	if (hw_sea.y < 0.001 || p.y > hw_sea.x) return vec3(1.0);
	float depth = hw_sea.x - p.y;
	return mix(vec3(1.0), mix(vec3(0.42, 0.78, 0.84), vec3(0.62, 0.88, 0.95), hw_sea.z), smoothstep(0.0, 14.0, depth));
}

// How dark it is at a point under the water (0: daylight, or the camera is not under it .. 1: the deep, or night).
float sea_dark(vec3 p, float night) {
	if (hw_sea.y < 0.001 || p.y > hw_sea.x) return 0.0;
	return max(night, smoothstep(4.0, 42.0, hw_sea.x - p.y));
}
