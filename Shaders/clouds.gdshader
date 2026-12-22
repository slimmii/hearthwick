// The wall of cloud round the world's end (World/Clouds.Wall.cs): one ribbon along the outline of the world, and behind it a
// bank of real cloud, marched through from where a ray meets the ribbon, out of the same billows as the clouds in the sky
// (cloud_dome.gdshader; here a few dozen metres large), shaded by a short march toward the light and coloured as the sky
// colours its clouds. It goes into the haze of the distance, the rain's and the fog's, and the storm's mist by itself.
// It is drawn after the water and before everything else that is see-through (RenderPriority), and writes no depth: nothing
// but the sky is behind it.
shader_type spatial;
render_mode unshaded, fog_disabled, cull_disabled, specular_disabled, shadows_disabled, depth_draw_never, blend_mix;

#include "res://Shaders/sky_common.gdshaderinc"

uniform vec3 lit_color : source_color = vec3(1.0);
uniform vec3 shade_color : source_color = vec3(0.72, 0.78, 0.9);
uniform vec3 rim_color : source_color = vec3(1.0, 0.95, 0.85);
uniform vec3 sky_top : source_color = vec3(0.3, 0.56, 0.9);
uniform vec3 sky_horizon : source_color = vec3(0.8, 0.9, 0.98);
uniform vec3 sky_ground : source_color = vec3(0.55, 0.65, 0.7);
uniform vec3 glow_color : source_color = vec3(1.0, 0.95, 0.85);
uniform float glow_amount = 0.3;
uniform vec3 sun_dir = vec3(0.0, 1.0, 0.0);
uniform vec3 light_dir = vec3(0.0, 1.0, 0.0);
uniform vec4 flash = vec4(0.0, 0.0, -1.0, 0.0);	// lightning: which way, how bright (sky.gdshader)
// the fog between it and the camera: its density and colour
uniform float mist_density = 0.0;
uniform vec3 mist_color : source_color = vec3(0.9, 0.93, 0.97);

uniform sampler2D map_tex : filter_linear_mipmap, repeat_enable;
uniform sampler3D shape_tex : filter_linear_mipmap, repeat_enable;
uniform sampler3D detail_tex : filter_linear_mipmap, repeat_enable;
uniform vec2 drift = vec2(0.0);		// metres
uniform int steps = 14;
uniform int light_steps = 3;

const float DEEP = 190.0;			// how thick the bank is
const float THICK = 0.075;

varying vec3 at;
varying vec3 outward;
varying float up;			// metres over the bank's foot
varying float high;			// how high it heaps at most

void vertex() {
	at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	outward = NORMAL;
	up = UV.x;
	high = UV.y;
}

// How dense the bank is at p, y metres over its foot, w metres behind the ribbon.
float dens(vec3 p, float y, float w, float lod, bool fine) {
	vec2 m = textureLod(map_tex, (p.xz - drift * 0.6) / 2880.0, 1.0).rg;
	float in_deep = clamp(w / DEEP, 0.0, 1.0);
	float top = high * (0.3 + 0.7 * m.r) * (0.35 + 0.65 * in_deep);
	float body = 1.0 - smoothstep(top * 0.45, top, y);
	body *= smoothstep(0.0, 0.42 + 0.3 * m.g, in_deep + 0.12);
	if (body <= 0.01) return 0.0;
	vec2 r = p.xz - drift * 0.6;
	vec3 q = vec3(r.x - 0.5 * p.y, p.y + 0.5 * r.x + 0.25 * r.y, r.y - 0.25 * p.y);	// (askew, as in cloud_dome.gdshader)
	float d = textureLod(shape_tex, q / 300.0, lod).r - (1.0 - body);
	if (d <= -0.02) return 0.0;
	if (fine) d -= (textureLod(detail_tex, q / 72.0, lod).r - 0.2) * 0.6 * (1.0 - smoothstep(0.15, 0.7, d));
	return clamp(d * 4.0, 0.0, 1.0);
}

void fragment() {
	vec3 rd = normalize(at - CAMERA_POSITION_WORLD);
	vec3 o = normalize(outward);
	float dist = distance(at, CAMERA_POSITION_WORLD);
	vec3 l = normalize(light_dir);
	float into = max(dot(rd, o), 0.12);
	float stride = DEEP / float(steps) * 1.15;
	float lod = clamp(log2(dist * 0.0011 / 4.7) + 0.6, 0.0, 2.5);
	float grain = fract(52.9829189 * fract(dot(floor(FRAGCOORD.xy), vec2(0.06711056, 0.00583715))));
	float t = stride * 0.45 * grain;
	float through = 1.0, sun = 0.0, sky = 0.0;
	for (int i = 0; i < steps; i++) {
		float w = t * into, y = up + rd.y * t;
		if (w > DEEP || y > high || through < 0.02) break;
		vec3 p = at + rd * t;
		float n = dens(p, y, w, lod, true);
		if (n > 0.0) {
			float tau = 0.0, s = 9.0, a = 9.0;
			for (int k = 0; k < light_steps; k++) {
				tau += dens(p + l * a, y + l.y * a, w + dot(l, o) * a, lod + 0.3, k == 0) * s;
				s *= 2.1; a += s;
			}
			tau *= THICK * 0.9;
			float light = exp(-tau) * 0.6 + exp(-tau * 0.25) * 0.27 + exp(-tau * 0.06) * 0.13;
			float lost = 1.0 - exp(-n * THICK * stride);
			float share = through * lost;
			sun += share * light;
			sky += share * mix(0.2, 1.0, smoothstep(0.0, high * 0.6, y)) * (1.0 - 0.45 * n * smoothstep(1.0, 0.2, through));
			through *= 1.0 - lost;
			t += stride * 0.6;
		} else t += stride;
	}
	float seen = 1.0 - through;
	if (seen < 0.004) discard;
	float lr = sun / seen, lg = sky / seen;
	float toward = max(dot(rd, l), 0.0);
	lr *= 1.0 + (pow(toward, 5.0) * 0.55 + pow(toward, 40.0) * 1.2) * (1.0 - 0.72 * seen);
	float lit = clamp((lr - 0.1) / 0.85, 0.0, 1.0);
	lit = mix(lit, sqrt(lit), 0.35);
	vec3 col = mix(shade_color * mix(0.6, 1.06, lg), lit_color, lit) + rim_color * max(lr - 0.9, 0.0) * 0.8;
	// haze with distance, toward the sky behind
	vec3 back = hw_sky_base(rd, sky_top, sky_horizon, sky_ground, glow_color, glow_amount, normalize(sun_dir));
	col = mix(col, back, (1.0 - exp(-dist / 1500.0)) * 0.8);
	if (flash.w > 0.0) col += vec3(0.75, 0.8, 1.0) * flash.w * (pow(max(dot(rd, flash.xyz), 0.0), 14.0) * (0.5 + 0.9 * lg) + 0.1);
	col = mix(col, mist_color, 1.0 - exp(-dist * mist_density));
	ALBEDO = col;
	// (its foot melts into the ground)
	ALPHA = seen;
}
