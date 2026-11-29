// The toon look (Shaders/toon.gdshader: vertex colour, a wide soft light band, a faint rim) plus a gentle wind sway for
// plants: vertices bend with their height above sway_start (quadratically, so stems stay rooted), in world space so a
// whole meadow leans the same way, with slow gusts. The phase comes from the instance's world position (MultiMeshes).
shader_type spatial;
render_mode specular_disabled;

global uniform float hw_night;

uniform vec4 albedo : source_color = vec4(1.0);
uniform float rim = 0.22;
uniform float wrap = 0.18;
uniform float softness = 0.5;
uniform float night_emission = 0.0;
// wind: a vertex sway_height metres above sway_start moves about `sway` metres
uniform float sway = 0.08;
uniform float sway_start = 0.0;
uniform float sway_height = 1.0;
uniform float sway_speed = 1.6;

vec3 srgb_to_linear(vec3 c) {
	return mix(c / 12.92, pow((c + vec3(0.055)) / 1.055, vec3(2.4)), step(vec3(0.04045), c));
}

void vertex() {
	// MultiMeshes with custom data (alpha 1) tint the parts built with a vertex alpha below 0.75 by INSTANCE_CUSTOM.rgb
	// (Instancer.cs, Foliage.Tint); everything else keeps its colour.
	if (COLOR.a < 0.75 && INSTANCE_CUSTOM.a > 0.5) COLOR.rgb *= INSTANCE_CUSTOM.rgb;
	COLOR.a = 1.0;
	vec3 origin = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz;
	float h = max(VERTEX.y - sway_start, 0.0) / sway_height;
	float k = h * h * sway;
	float t = TIME * sway_speed + origin.x * 0.21 + origin.z * 0.17;
	float gust = 0.55 + 0.45 * sin(TIME * 0.31 + origin.x * 0.011 + origin.z * 0.013);
	vec2 off = vec2(sin(t) + 0.35 * sin(t * 2.3 + 1.7) + 0.6, cos(t * 0.8 + 0.6) * 0.5 + 0.3) * k * gust;
	// the offset is in world space: bring it into the instance's local space
	VERTEX += transpose(MODEL_NORMAL_MATRIX) * vec3(off.x, 0.0, off.y);
}

void fragment() {
	vec4 c = albedo * vec4(srgb_to_linear(COLOR.rgb), COLOR.a);
	ALBEDO = c.rgb;
	ROUGHNESS = 1.0;
	SPECULAR = 0.0;
	float f = 1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0);
	EMISSION = ALBEDO * pow(f, 3.0) * rim + ALBEDO * night_emission * hw_night;
}

void light() {
	float ndl = dot(NORMAL, LIGHT);
	float lit = smoothstep(-wrap, -wrap + softness, ndl);
	DIFFUSE_LIGHT += LIGHT_COLOR / PI * ATTENUATION * lit;
}
