// The short grass round the camera (World/Lawn.cs): blades of the ground's own colour, dark at the root and light at
// the tip, lit as the ground under them is, so from a few metres on nobody sees where the one ends and the other begins.
// INSTANCE_CUSTOM: the ground's colour there (sRGB) and how many metres off a road's or a plaza's edge it is; UV.y how
// far up the blade, UV.x which blade. It shrinks into the ground at the end of its reach, and parts round whoever walks.
shader_type spatial;
render_mode specular_disabled, cull_disabled;

#include "res://Shaders/shade.gdshaderinc"
#include "res://Shaders/weather.gdshaderinc"
global uniform vec4 hw_push0;
global uniform vec4 hw_push1;
global uniform vec4 hw_push2;
global uniform vec4 hw_push3;

uniform sampler2D noise_tex : hint_default_white, filter_linear_mipmap, repeat_enable;
uniform float reach = 30.0;
uniform float wrap = 0.3;
uniform float softness = 0.6;

varying flat vec3 ground_up;
varying flat float sunny;

vec2 part(vec4 p, vec3 wp) {
	if (p.w <= 0.0) return vec2(0.0);
	vec2 d = wp.xz - p.xz;
	float dist = length(d);
	if (dist >= p.w) return vec2(0.0);
	float f = 1.0 - dist / p.w;
	return d / max(dist, 0.001) * f * f * (3.0 - 2.0 * f) * (1.0 - smoothstep(1.2, 2.0, abs(wp.y - (p.y + 0.7))));
}

void vertex() {
	vec3 origin = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz;
	vec3 foot = (MODEL_MATRIX * vec4(VERTEX.x, 0.0, VERTEX.z, 1.0)).xyz;
	// (the same noises as in terrain.gdshader: its colours, and where a road's edge wanders)
	float n1 = textureLod(noise_tex, origin.xz / 23.0, 0.0).r;
	float n2 = textureLod(noise_tex, origin.xz / 5.0 + vec2(0.37, 0.11), 0.0).r;
	float grow = smoothstep(0.0, 0.5, INSTANCE_CUSTOM.a + (n2 - 0.85) * 3.0 - 0.2);
	grow *= 1.0 - smoothstep(reach * 0.62, reach * 0.98, distance(origin.xz, CAMERA_POSITION_WORLD.xz));
	VERTEX.y *= grow;
	VERTEX.xz *= 0.35 + 0.65 * grow;
	vec3 c = srgb_to_linear(INSTANCE_CUSTOM.rgb) * (0.86 + 0.2 * n1 + 0.1 * (n2 - 0.85));
	c *= 1.0 + 0.5 * (textureLod(noise_tex, origin.zx / 9.0 + vec2(0.63, 0.21), 0.0).r - 0.85);
	COLOR.rgb = c * mix(vec3(0.62, 0.78, 0.76), vec3(1.5, 1.36, 1.06), UV.y * (0.72 + 0.28 * UV.x));
	// wind, and whoever walks through
	float k = UV.y * UV.y;
	float t = TIME * 1.7 + foot.x * 0.35 + foot.z * 0.22;
	float gust = 0.5 + 0.5 * sin(TIME * 0.31 + foot.x * 0.03 + foot.z * 0.037);
	vec2 off = vec2(sin(t) + 0.6, cos(t * 0.8) * 0.5 + 0.3) * 0.035 * gust * k * grow;
	vec2 aside = part(hw_push0, foot) + part(hw_push1, foot) + part(hw_push2, foot) + part(hw_push3, foot);
	off += aside * 0.16 * UV.y * grow;
	vec3 w = vec3(off.x, -0.45 * length(aside) * 0.16 * UV.y, off.y);
	VERTEX += transpose(MODEL_NORMAL_MATRIX) * w;
	// (wet as the ground under it)
	COLOR.rgb *= mix(vec3(1.0), vec3(0.8, 0.84, 0.82), hw_weather.x);
	sunny = sun_through(origin.xz);
	ground_up = normalize(mat3(VIEW_MATRIX) * MODEL_MATRIX[1].xyz);
}

void fragment() {
	NORMAL = ground_up;
	ALBEDO = COLOR.rgb;
	ROUGHNESS = 1.0;
	SPECULAR = 0.0;
}

void light() {
	float ndl = dot(NORMAL, LIGHT);
	// a blade between the eye and the sun glows a little
	float through = pow(max(dot(-LIGHT, VIEW), 0.0), 3.0) * 0.35;
	DIFFUSE_LIGHT += LIGHT_COLOR / PI * ATTENUATION * (LIGHT_IS_DIRECTIONAL ? sunny : 1.0) * (sun_light(ndl, wrap, softness, 0.3) + through * vec3(1.0, 1.0, 0.5));
}
