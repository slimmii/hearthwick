// The glowing crystals of the caves: light that sits inside the stone, brightest toward the tip (vertex alpha, 0 at the foot
// .. 1 at the point) and along the edges, each facet still catching the lantern in its own way.
shader_type spatial;
render_mode specular_disabled;

#include "res://Shaders/shade.gdshaderinc"

uniform float glow = 1.0;
varying vec3 way;

void vertex() {
	COLOR.rgb = srgb_to_linear(COLOR.rgb);
	way = (MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz;
}

void fragment() {
	float f = 1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0);
	// (every facet its own share of the light within)
	float facet = 0.72 + 0.28 * sin(way.x * 7.0 + way.z * 11.0 + way.y * 5.0);
	ALBEDO = COLOR.rgb * 0.55;
	EMISSION = COLOR.rgb * glow * facet * (0.22 + 0.75 * COLOR.a * COLOR.a + 0.7 * f * f);
	ROUGHNESS = 1.0;
	SPECULAR = 0.0;
}

void light() {
	float ndl = dot(NORMAL, LIGHT);
	DIFFUSE_LIGHT += LIGHT_COLOR / PI * ATTENUATION * sun_light(ndl, 0.3, 0.6, 0.0);
	SPECULAR_LIGHT += LIGHT_COLOR / PI * ATTENUATION * 0.8 * pow(max(dot(NORMAL, normalize(LIGHT + VIEW)), 0.0), 60.0) * smoothstep(0.0, 0.2, ndl);
}
