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
#include "res://Shaders/shade.gdshaderinc"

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

#ifdef RUIN
// Drowned stone and wood (SeaMat.Ruin): alpha 0.88 stone laid in courses, 0.6 wood with a grain, 1 carved.
varying vec3 local_pos;
varying vec3 local_normal;
varying float made_of;

float ruin_hash(vec2 p) {
	p = fract(p * vec2(0.1031, 0.1030));
	p += dot(p, p.yx + 33.33);
	return fract((p.x + p.y) * p.y);
}

float ruin_noise(vec2 p) {
	vec2 i = floor(p), f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(ruin_hash(i), ruin_hash(i + vec2(1.0, 0.0)), f.x), mix(ruin_hash(i + vec2(0.0, 1.0)), ruin_hash(i + vec2(1.0, 1.0)), f.x), f.y);
}

vec3 worn(vec3 c) {
	vec3 n = abs(local_normal);
	vec2 p = (n.y > 0.62 ? local_pos.xz : n.x > n.z ? local_pos.zy : local_pos.xy) + 40.0;
	float blur = fwidth(p.x) + fwidth(p.y);
	if (made_of < 0.75) {
		float g = ruin_noise(p * vec2(2.1, 24.0)) * 0.6 + ruin_noise(p * vec2(5.0, 61.0)) * 0.4;
		return c * mix(1.0, 0.74 + 0.5 * g, 1.0 - smoothstep(0.03, 0.12, blur));
	}
	float pits = ruin_noise(p * 4.3) * 0.6 + ruin_noise(p * 13.0) * 0.4;
	c *= mix(1.0, 0.86 + 0.28 * pits, 1.0 - smoothstep(0.06, 0.25, blur));
	if (made_of > 0.95) return c;
	const float high = 0.44;
	float row = floor(p.y / high), len = 0.62 + 0.5 * ruin_hash(vec2(row, 7.0)), x = p.x / len + ruin_hash(vec2(row, 3.0)) * 5.0;
	vec2 f = vec2(fract(x) * len, fract(p.y / high) * high);
	float edge = min(min(f.x, len - f.x), min(f.y, high - f.y)) + (pits - 0.5) * 0.045;
	float joint = 1.0 - smoothstep(0.008, 0.034, edge);
	float bevel = smoothstep(0.1, 0.03, high - f.y) - smoothstep(0.1, 0.03, f.y);
	float seen = 1.0 - smoothstep(0.05, 0.2, blur);
	return c * (1.0 + (ruin_hash(vec2(floor(x), row)) - 0.5) * 0.26 + seen * (0.1 * bevel - 0.42 * joint));
}
#endif

void vertex() {
#ifdef RUIN
	local_pos = VERTEX;
	local_normal = NORMAL;
	made_of = COLOR.a;
#endif
	lit_part = COLOR.a < 0.4 ? 1.0 : 0.0;
	alive = INSTANCE_CUSTOM.a > 0.5 && swim <= 0.0 && COLOR.a < 0.75 ? 1.0 : 0.0;
	if (swim <= 0.0 && COLOR.a < 0.75 && INSTANCE_CUSTOM.a > 0.5) COLOR.rgb *= INSTANCE_CUSTOM.rgb;
	COLOR = vec4(srgb_to_linear(COLOR.rgb), 1.0);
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
	vec3 c = COLOR.rgb;
#ifdef RUIN
	if (lit_part < 0.5) c = worn(c);
#endif
	float share = sky_share(normalize(world_normal).y);
	vec3 a = c * (1.0 + 1.3 * caustic_light(world_pos, share * 2.0 - 1.0, hw_time, hw_night)) * sea_tint(world_pos);
	ALBEDO = a;
	ROUGHNESS = 1.0;
	SPECULAR = 0.0;
	float f = 1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0);
	AO = sky_light(share);
	EMISSION = edge_light(a, share, f, rim) + c * lit_part * glow * (0.75 + 0.35 * f);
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
	DIFFUSE_LIGHT += LIGHT_COLOR / PI * ATTENUATION * sun_light(ndl, wrap, softness, 0.35);
}
