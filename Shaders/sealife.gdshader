// What grows, swims and stands under the sea (SeaLife/): the toon look with the light rippling over it and the reds gone
// with the depth (caustics.gdshaderinc), and of itself:
//   - plants sway in the swell: a slow, wide roll that grows with the height over the foot (sway, sway_height)
//   - fish wiggle: the body bends sideways in a wave that runs to the tail (swim: metres at the tail of a fish one metre
//     long); INSTANCE_CUSTOM.x is its phase, .y how hard it swims
//   - a ray flaps (flap: metres at a wing's tip, its wings along x), a whale's tail beats up and down (wave: metres at
//     wave_len behind the middle)
//   - parts built with a vertex alpha of about 0.25 (SeaMat.Lit) shine of themselves, in the deep and at night
//   - parts with an alpha below 0.75 are tinted by INSTANCE_CUSTOM.rgb on plants (alpha 1), as in foliage.gdshader
shader_type spatial;
render_mode specular_disabled;

global uniform float hw_night;
global uniform float hw_time;
global uniform vec4 hw_push0;
// where mermaids swam a moment ago (Diving/MermaidGlow.cs): 0..1 over the floor, one texel a metre, going round every
// 128 m; what grows there has lit up and fades again
global uniform sampler2D hw_wake : filter_linear, repeat_enable;
#include "res://Shaders/caustics.gdshaderinc"

uniform float sway = 0.0;
uniform float sway_height = 1.0;
uniform float sway_speed = 0.7;
uniform float push = 0.0;
uniform float sight = 47.0;
uniform float swim = 0.0;
uniform float flap = 0.0;
uniform float wave = 0.0;
uniform float wave_len = 5.0;
uniform float beat = 1.0;
uniform float glow = 1.0;
uniform float rim = 0.22;
uniform float wrap = 0.18;
uniform float softness = 0.5;

varying vec3 world_pos;
varying vec3 world_normal;
varying float lit_part;
varying float alive;

vec3 srgb_to_linear(vec3 c) {
	return mix(c / 12.92, pow((c + vec3(0.055)) / 1.055, vec3(2.4)), step(vec3(0.04045), c));
}

void vertex() {
	lit_part = COLOR.a < 0.4 ? 1.0 : 0.0;
	alive = INSTANCE_CUSTOM.a > 0.5 && swim <= 0.0 && COLOR.a < 0.75 ? 1.0 : 0.0;
	if (swim <= 0.0 && COLOR.a < 0.75 && INSTANCE_CUSTOM.a > 0.5) COLOR.rgb *= INSTANCE_CUSTOM.rgb;
	COLOR.a = 1.0;
	if (swim > 0.0) {
		// (the nose at z = -0.5, the tail's tips at +0.5)
		float k = clamp(VERTEX.z + 0.5, 0.0, 1.0);
		float a = INSTANCE_CUSTOM.x * 6.2832 + hw_time * (5.0 + 7.0 * INSTANCE_CUSTOM.y) - k * 4.0;
		VERTEX.x += sin(a) * swim * k * k * (0.5 + 0.5 * INSTANCE_CUSTOM.y);
		NORMAL.z -= NORMAL.x * cos(a) * swim * 3.0 * k;
	}
	if (flap > 0.0) {
		float k = abs(VERTEX.x);
		float a = hw_time * beat * 2.2 - k * 1.5 + MODEL_MATRIX[3].x * 0.02;
		VERTEX.y += flap * pow(k, 1.6) * (sin(a) + 0.25);
		NORMAL.x -= sign(VERTEX.x) * NORMAL.y * flap * 1.3 * sin(a);
	}
	if (wave > 0.0) {
		float k = clamp(VERTEX.z / wave_len, 0.0, 1.0);
		float a = hw_time * beat * 1.3 - k * 1.2;
		VERTEX.y += wave * k * k * sin(a);
		NORMAL.z -= NORMAL.y * wave * 0.4 * k * sin(a);
	}
	if (sway > 0.0) {
		vec3 origin = MODEL_MATRIX[3].xyz;
		float h = max(VERTEX.y, 0.0) / sway_height;
		float k = h * sqrt(h) * sway;
		float t = hw_time * sway_speed + origin.x * 0.13 + origin.z * 0.09 - VERTEX.y * 0.35;
		vec3 off = vec3(sin(t) + 0.3 * sin(t * 2.7 + 1.0), 0.0, 0.6 * cos(t * 0.83 + 0.7)) * k;
		if (push > 0.0 && hw_push0.w > 0.0) {
			// a diver parts them
			vec3 wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
			vec3 d = wp - (hw_push0.xyz + vec3(0.0, 0.6, 0.0));
			float r = length(d);
			float f = 1.0 - smoothstep(0.3, 1.7, r);
			off.xz += d.xz / max(r, 0.2) * f * push * min(h * 2.0, 1.0);
		}
		VERTEX += transpose(MODEL_NORMAL_MATRIX) * off;
	}
	if (swim <= 0.0 && INSTANCE_CUSTOM.a > 0.5) {
		// (what grows comes up out of the floor as one nears it, before its cell is hidden: SeaGardenFeature's Sight)
		VERTEX *= 1.0 - smoothstep(sight, sight + 14.0, distance(MODEL_MATRIX[3].xyz, CAMERA_POSITION_WORLD));
	}
	world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	world_normal = (MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz;
}

void fragment() {
	vec3 c = srgb_to_linear(COLOR.rgb);
	vec3 a = c * (1.0 + 1.3 * caustic_light(world_pos, normalize(world_normal).y, hw_time, hw_night)) * sea_tint(world_pos);
	ALBEDO = a;
	ROUGHNESS = 1.0;
	SPECULAR = 0.0;
	float f = 1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0);
	EMISSION = a * pow(f, 3.0) * rim + c * lit_part * glow * (0.75 + 0.35 * f);
	if (alive > 0.5 && hw_sea.y > 0.0) {
		float w = texture(hw_wake, world_pos.xz / 128.0).r * (1.0 - smoothstep(44.0, 56.0, distance(world_pos.xz, CAMERA_POSITION_WORLD.xz)));
		if (w > 0.004) {
			// (a shimmer running up it)
			float run = 0.72 + 0.28 * sin(hw_time * 3.2 - world_pos.y * 5.0 + world_pos.x * 1.7 + world_pos.z * 1.3);
			EMISSION += c * w * run * mix(0.18, 1.0, sea_dark(world_pos, hw_night)) * (0.4 + 1.7 * f * f + 1.5 * lit_part);
		}
	}
}

void light() {
	float ndl = dot(NORMAL, LIGHT);
	float lit = smoothstep(-wrap, -wrap + softness, ndl);
	DIFFUSE_LIGHT += LIGHT_COLOR / PI * ATTENUATION * lit;
}
