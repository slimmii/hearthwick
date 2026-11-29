// The ground: painted vertex colours, a soft world-space variation, cobbles where the vertex alpha says so (plaza),
// and the same soft toon light as everything else.
shader_type spatial;
render_mode specular_disabled;

uniform sampler2D noise_tex : hint_default_white, filter_linear_mipmap, repeat_enable;
uniform sampler2D cobble_tex : hint_default_white, filter_linear_mipmap_anisotropic, repeat_enable;
uniform float wrap = 0.3;
uniform float softness = 0.6;

varying vec3 world_pos;

void vertex() {
	world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

vec3 srgb_to_linear(vec3 c) {
	return mix(c / 12.92, pow((c + vec3(0.055)) / 1.055, vec3(2.4)), step(vec3(0.04045), c));
}

void fragment() {
	vec3 c = srgb_to_linear(COLOR.rgb);
	float n1 = texture(noise_tex, world_pos.xz / 23.0).r;
	float n2 = texture(noise_tex, world_pos.xz / 5.0 + vec2(0.37, 0.11)).r;
	c *= 0.9 + 0.12 * n1 + 0.08 * (n2 - 0.85);
	float cob = 1.0 - COLOR.a;
	if (cob > 0.01) {
		float p = texture(cobble_tex, world_pos.xz / 2.6).r;
		c = mix(c, c * p * 1.08, cob);
	}
	ALBEDO = c;
	ROUGHNESS = 1.0;
	SPECULAR = 0.0;
}

void light() {
	float ndl = dot(NORMAL, LIGHT);
	float lit = smoothstep(-wrap, -wrap + softness, ndl);
	DIFFUSE_LIGHT += LIGHT_COLOR / PI * ATTENUATION * lit;
}
