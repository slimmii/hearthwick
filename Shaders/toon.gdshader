// Soft toy-like shading: vertex colour x albedo (x an optional greyscale pattern texture), a wide soft light band,
// a faint rim light and an optional night glow (windows, lanterns) driven by the global hw_night. Under water, seen by
// a diver, the light ripples over it (caustics.gdshaderinc).
shader_type spatial;
render_mode specular_disabled;

global uniform float hw_night;
global uniform float hw_time;
#include "res://Shaders/caustics.gdshaderinc"

uniform vec4 albedo : source_color = vec4(1.0);
uniform sampler2D pattern : source_color, hint_default_white, filter_linear_mipmap_anisotropic, repeat_enable;
uniform float pattern_mix = 0.0;
uniform float rim = 0.22;
uniform vec4 emission : source_color = vec4(0.0);
uniform float night_emission = 0.0;
// shining of itself in the dark of the sea (a mermaid's tail)
uniform float sea_glow = 0.0;
uniform float wrap = 0.18;
uniform float softness = 0.5;

varying vec3 world_pos;
varying vec3 world_normal;

void vertex() {
	world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	world_normal = (MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz;
}

vec3 srgb_to_linear(vec3 c) {
	return mix(c / 12.92, pow((c + vec3(0.055)) / 1.055, vec3(2.4)), step(vec3(0.04045), c));
}

void fragment() {
	vec4 c = albedo * vec4(srgb_to_linear(COLOR.rgb), COLOR.a);
	vec3 p = texture(pattern, UV).rgb;
	c.rgb *= mix(vec3(1.0), p, pattern_mix);
	c.rgb *= 1.0 + 1.3 * caustic_light(world_pos, normalize(world_normal).y, hw_time, hw_night);
	c.rgb *= sea_tint(world_pos);
	ALBEDO = c.rgb;
	ROUGHNESS = 1.0;
	SPECULAR = 0.0;
	float f = 1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0);
	EMISSION = emission.rgb + ALBEDO * pow(f, 3.0) * rim + ALBEDO * night_emission * max(hw_night, sea_dark(world_pos, 0.0));
	if (sea_glow > 0.0) EMISSION += c.rgb * sea_glow * sea_dark(world_pos, hw_night) * (0.55 + 0.9 * f);
}

void light() {
	float ndl = dot(NORMAL, LIGHT);
	float lit = smoothstep(-wrap, -wrap + softness, ndl);
	DIFFUSE_LIGHT += LIGHT_COLOR / PI * ATTENUATION * lit;
}
