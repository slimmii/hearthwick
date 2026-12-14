// Jellyfish (SeaLife/SeaCreaturesFeature.cs): see-through bells that shine a little and pulse (the bell draws in and
// opens, the frills and threads trail after it). INSTANCE_CUSTOM.x: the phase (0..1), .y how fast, .z how lit up it is (a mermaid
// swam by: Diving/MermaidGlow.cs); COLOR the tint.
shader_type spatial;
render_mode specular_disabled, cull_disabled, blend_mix, depth_draw_opaque;

global uniform float hw_time;
uniform float glow = 1.1;
varying float stirred;

vec3 srgb_to_linear(vec3 c) {
	return mix(c / 12.92, pow((c + vec3(0.055)) / 1.055, vec3(2.4)), step(vec3(0.04045), c));
}

void vertex() {
	stirred = INSTANCE_CUSTOM.z;
	float a = hw_time * (1.6 + INSTANCE_CUSTOM.y) + INSTANCE_CUSTOM.x * 6.2832;
	// a quick squeeze and a slow opening
	float p = pow(0.5 + 0.5 * sin(a), 2.0);
	if (VERTEX.y > -0.03) {
		float rim_k = 1.0 - smoothstep(0.0, 0.26, VERTEX.y);
		VERTEX.xz *= 1.0 + (0.12 - 0.34 * p) * rim_k;
		VERTEX.y *= 1.0 + 0.16 * p;
	} else {
		float d = -VERTEX.y;
		VERTEX.xz *= 1.0 + (0.12 - 0.34 * p) * exp(-d * 2.0);
		VERTEX.x += 0.05 * d * sin(a * 0.5 - d * 5.0);
		VERTEX.z += 0.05 * d * cos(a * 0.43 - d * 4.3);
	}
}

void fragment() {
	vec3 c = srgb_to_linear(COLOR.rgb);
	float f = 1.0 - abs(dot(NORMAL, VIEW));
	ALBEDO = c;
	EMISSION = c * glow * (0.35 + 0.9 * f * f) * (1.0 + 2.2 * stirred);
	ALPHA = clamp(0.34 + 0.5 * f + 0.12 * stirred, 0.0, 0.9);
	ROUGHNESS = 1.0;
	SPECULAR = 0.0;
}
