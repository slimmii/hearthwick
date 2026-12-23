// A storybook sky: a soft gradient from the hazy horizon to a deeper zenith, a round sun with a warm glow that hugs the
// horizon at sunrise / sunset, the clouds (painted by cloud_dome.gdshader into a panorama of how much light there is in
// them; the hour's colours are put in here), and at night round twinkling stars and a moon, and over the north, some
// nights, the northern lights. DayNight.cs sets the uniforms (ten times a second); the wall of cloud round the world's end
// (World/Clouds.Wall.cs) shares sky_common.
// Everything is smooth noise on an integer hash, so it stays continuous at any distance.
shader_type sky;

#include "res://Shaders/sky_common.gdshaderinc"
#include "res://Shaders/clouds.gdshaderinc"

uniform vec3 top_color : source_color = vec3(0.3, 0.56, 0.9);
uniform vec3 horizon_color : source_color = vec3(0.8, 0.9, 0.98);
uniform vec3 ground_color : source_color = vec3(0.55, 0.65, 0.7);
uniform vec3 sun_color : source_color = vec3(1.0, 0.95, 0.82);
uniform vec3 glow_color : source_color = vec3(1.0, 0.95, 0.85);
uniform float glow_amount = 0.3;
uniform vec3 cloud_lit : source_color = vec3(1.0);
uniform vec3 cloud_shade : source_color = vec3(0.66, 0.725, 0.86);
uniform vec3 cloud_rim : source_color = vec3(1.0, 0.95, 0.85);
uniform float night = 0.0;
uniform vec3 sun_dir = vec3(0.0, 1.0, 0.0);
uniform vec3 moon_dir = vec3(0.0, -1.0, 0.0);
uniform float moon_phase = 0.5;				// 0 new, 0.25 the first quarter, 0.5 full, 0.75 the last (Moonlight/Model/Moon.cs)
uniform float starlight = 1.0;				// the stars stand out the more, the less moon there is
uniform vec3 light_dir = vec3(0.3, 0.85, 0.4);	// what lights the clouds: the sun, or the moon at night
uniform float sky_clock = 0.0;				// seconds, wrapped at an hour (twinkling)
uniform float grey = 0.0;					// a closed sky: neither sun nor stars come through its haze
uniform float veil = 0.0;					// the haze of rain and of fog: how dense it lies on the land, and its colour
uniform vec3 veil_color : source_color = vec3(0.9);
uniform vec4 flash = vec4(0.0, 0.0, -1.0, 0.0);	// lightning in the clouds: which way, how bright
uniform float aurora = 0.0;					// the northern lights: 0 none .. 1 a strong night (DayNight)

// the clouds (Skies/CloudDome.cs paints them): the last two panoramas, how far the wind has moved each since, and how far one
// has given way to the other
uniform sampler2D pano_a : hint_default_transparent, filter_linear, repeat_enable;
uniform sampler2D pano_b : hint_default_transparent, filter_linear, repeat_enable;
uniform vec2 moved_a = vec2(0.0);
uniform vec2 moved_b = vec2(0.0);
uniform float pano_mix = 1.0;
uniform float cloud_on = 0.0;

vec4 pano(sampler2D tex, vec3 d) {
	vec2 uv = pano_uv(d);
	float half_px = 0.5 / float(textureSize(tex, 0).y);
	return textureLod(tex, vec2(uv.x, clamp(uv.y, half_px, 1.0 - half_px)), 0.0);
}

vec3 stars(vec3 d) {
	vec3 a = abs(d);
	vec2 uv;
	int face;
	if (a.x >= a.y && a.x >= a.z) { uv = d.zy / a.x; face = d.x > 0.0 ? 0 : 1; }
	else if (a.y >= a.z) { uv = d.xz / a.y; face = d.y > 0.0 ? 2 : 3; }
	else { uv = d.xy / a.z; face = d.z > 0.0 ? 4 : 5; }
	const float N = 22.0;
	vec2 g = (uv * 0.5 + 0.5) * N;
	vec2 cell = floor(g);
	ivec2 ci = ivec2(cell) + ivec2(face * 101, face * 37);
	vec2 r = hw_hash2(ci);
	if (r.x < 0.6) return vec3(0.0);
	vec2 r2 = hw_hash2(ci + ivec2(7919, 1049));
	vec2 pos = cell + 0.22 + 0.56 * r2;
	float dist = length(g - pos) * (2.0 / N);	// ~radians
	float big = r.y * r.y;
	float size = mix(0.0024, 0.0048, big);
	float s = smoothstep(size, size * 0.2, dist);
	float tw = 0.72 + 0.28 * sin(sky_clock * (0.8 + 2.2 * r2.x) + r2.y * 40.0);
	vec3 tint = mix(vec3(1.0, 0.9, 0.75), vec3(0.78, 0.86, 1.0), r2.x);
	return tint * s * tw * (0.5 + 1.5 * big);
}

// One curtain of the northern lights: a sheet of light standing east to west over the land to the north (at z = -dist,
// waving), from its hem at height 1 up to top. The view ray is cut with the sheet (its waving counted in by one step),
// and where it meets it the light is brightest just above the hem and fades upward, in upright rays (noise along the
// sheet, so they crowd together toward the east and the west, where the sheet runs away from the eye): green at the
// hem, teal and violet above. t turns once an hour (the sky clock wraps there), so everything moves in whole turns.
vec3 curtain(vec3 d, float dist, float top, float seed, float t) {
	if (d.z > -0.04) return vec3(0.0);
	float x = dist * d.x / -d.z;
	float wave = sin(x * 0.42 + seed * 2.1 + 1.3 * sin(t * 53.0 + seed)) * 0.3
		+ sin(x * 1.07 - seed * 3.7 + 1.6 * cos(t * 37.0 + seed * 2.0)) * 0.13;
	float s = dist * (1.0 + wave) / -d.z;
	x = s * d.x;
	float y = s * d.y;
	// the rays: bright and dim strands that shimmer in place, and fringe the hem
	vec2 shimmer = 1.6 * vec2(cos(t * 120.0 + seed), sin(t * 120.0 + seed));
	float strand = hw_vnoise(vec2(x * 7.0 + seed * 31.0, seed * 9.0) + shimmer) * 0.7
		+ hw_vnoise(vec2(x * 19.0 - seed * 17.0, seed * 4.0) - shimmer) * 0.3;
	float v = (y - 1.0 - (strand - 0.5) * 0.16) / (top - 1.0);
	if (v < -0.1 || v > 1.0) return vec3(0.0);
	float glow = smoothstep(-0.08, 0.03, v) * (0.2 + 0.8 * pow(1.0 - clamp(v, 0.0, 1.0), 2.2)) * (1.0 - smoothstep(0.7, 1.0, v));
	glow *= mix(1.0, 0.25 + 1.2 * smoothstep(0.2, 0.8, strand), 0.3 + 0.6 * clamp(v, 0.0, 1.0));
	// stretches of the curtain flare up and die down
	vec2 slow = 1.2 * vec2(cos(t * 23.0 + seed * 3.0), sin(t * 23.0 + seed * 3.0));
	glow *= 0.2 + 0.8 * smoothstep(0.28, 0.66, hw_vnoise(vec2(x * 0.45 + seed * 13.0, seed * 5.0) + slow));
	// far along the sheet it thins out (and the rays would get finer than a pixel)
	glow *= 1.0 - smoothstep(2.6, 5.5, s / dist);
	vec3 c = mix(vec3(0.09, 1.0, 0.26), vec3(0.05, 0.78, 0.6), smoothstep(0.2, 0.65, v));
	c = mix(c, vec3(0.62, 0.2, 0.95), smoothstep(0.45, 0.95, v) * 0.92);
	return c * glow;
}

// The northern lights: three curtains, the nearest high in the northern sky, the farthest low over the mountains.
vec3 northern_lights(vec3 d) {
	float t = sky_clock * (TAU / 3600.0);
	vec3 c = curtain(d, 1.15, 2.2, 1.0, t) * 0.8 + curtain(d, 2.0, 2.3, 2.0, t) + curtain(d, 3.3, 2.1, 3.0, t) * 0.85;
	return c * smoothstep(0.03, 0.14, d.y);
}

void sky() {
	vec3 d = normalize(EYEDIR);
	float h = d.y;
	vec3 sun = normalize(sun_dir);
	vec3 moon = normalize(moon_dir);
	float day = 1.0 - night;
	vec3 base = hw_sky_base(d, top_color, horizon_color, ground_color, glow_color, glow_amount, sun);
	vec3 col = base;
	float above = smoothstep(-0.03, 0.01, h);

	// sun: a soft round disc with a halo
	float sang = sqrt(2.0 * max(1.0 - dot(d, sun), 0.0));	// angle to the sun, radians
	float sun_vis = smoothstep(-0.1, 0.02, sun.y) * day * (1.0 - 0.7 * grey);
	float disc = 1.0 - smoothstep(0.029, 0.034, sang);
	col = mix(col, sun_color * 1.7, disc * sun_vis * above);
	col += sun_color * (exp(-sang * 22.0) * 0.4 + exp(-sang * 6.0) * 0.08) * sun_vis * above;

	// night: stars and a moon with soft grey seas
	if (night > 0.01) {
		if (h > -0.02 && !AT_CUBEMAP_PASS) col += stars(d) * night * starlight * smoothstep(0.0, 0.3, h);
		float mang = sqrt(2.0 * max(1.0 - dot(d, moon), 0.0));
		float mdisc = (1.0 - smoothstep(0.034, 0.038, mang)) * above;
		vec3 mx = normalize(cross(moon, vec3(0.0, 1.0, 0.0)));
		vec3 my = cross(mx, moon);
		vec2 muv = vec2(dot(d, mx), dot(d, my)) / 0.036;
		float seas = hw_vnoise(muv * 1.6 + 3.0) * 0.6 + hw_vnoise(muv * 3.4 + 8.0) * 0.4;
		vec3 mcol = mix(vec3(1.0, 0.97, 0.88), vec3(0.64, 0.67, 0.8), smoothstep(0.42, 0.68, seas));
		float mz = sqrt(max(1.0 - dot(muv, muv), 0.0));
		mcol *= 0.82 + 0.18 * mz;
		// a ball in the sun's light, which comes round it from one night to the next: waxing it is the right side that is lit (its
		// west), the whole of it leaning a little; the rest is as dark as the sky, with a breath of the earth's own light on it
		float turn = moon_phase * TAU, share = 0.5 - 0.5 * cos(turn);
		vec2 lean = vec2(muv.x * 0.94 + muv.y * 0.34, muv.y * 0.94 - muv.x * 0.34);
		float mlit = smoothstep(-0.05, 0.2, dot(vec3(lean, mz), vec3(sin(turn), 0.0, -cos(turn))));
		vec3 unlit = base + mcol * vec3(0.035, 0.045, 0.075) * (1.0 - 0.5 * share);
		col = mix(col, mix(unlit, mcol * 1.05, mlit), mdisc * night);
		col += vec3(0.55, 0.65, 1.0) * (exp(-mang * 25.0) * 0.22 + exp(-mang * 5.0) * 0.06) * night * above * (0.04 + 0.96 * share) * mix(1.0, 1.35, smoothstep(0.9, 1.0, share));
		// the northern lights (behind the clouds; the fog's radiance map makes do with a breath of their green)
		if (aurora > 0.005) {
			if (AT_CUBEMAP_PASS) col += vec3(0.02, 0.1, 0.06) * aurora * smoothstep(0.1, -0.6, d.z) * above;
			else col += northern_lights(d) * aurora * 0.72;
		}
	}

	// clouds: how much of the sun's and of the sky's light there is in each, in the hour's colours
	if (h > PANO_LOW && cloud_on > 0.0) {
		// lightning glows through them, where it is
		vec3 bolt = vec3(0.0);
		float struck = 0.0;
		if (flash.w > 0.0) {
			struck = pow(max(dot(d, flash.xyz), 0.0), 14.0);
			bolt = vec3(0.75, 0.8, 1.0) * flash.w;
		}
		// it rains out of a closed sky: behind the gaps in the clouds there is more cloud
		float deck = smoothstep(0.93, 1.0, grey);
		if (deck > 0.0) col = mix(col, mix(mix(cloud_shade * 0.86, cloud_lit, 0.22), base, 0.6 * exp(-max(h, 0.0) * 9.0)) + bolt * (struck * 0.9 + 0.1), deck * smoothstep(PANO_LOW, 0.01, h));
		vec4 c = pano_mix >= 1.0 ? pano(pano_b, pano_then(d, moved_b)) : mix(pano(pano_a, pano_then(d, moved_a)), pano(pano_b, pano_then(d, moved_b)), pano_mix);
		if (c.a > 0.002) {
			vec3 l = c.rgb / c.a;
			float lit = clamp((l.r - 0.1) / 0.85, 0.0, 1.0);
			lit = mix(lit, sqrt(lit), 0.35);
			vec3 cc = mix(cloud_shade * mix(0.52, 1.06, l.g), cloud_lit, lit) + cloud_rim * max(l.r - 0.9, 0.0) * 0.8;
			// far clouds sink into the horizon's haze
			cc = mix(cc, base, clamp(l.b, 0.0, 1.0) * 0.85);
			cc += bolt * (struck * (0.5 + 0.9 * l.g) + 0.1);
			col = mix(col, cc, c.a * smoothstep(PANO_LOW, 0.01, h));
		}
	}
	// rain's haze and fog lie on the land, some hundred metres deep: one looks through all of it toward the horizon, out of
	// it overhead; the sun stands in it as a pale glow
	if (veil > 0.0) {
		float lost = 1.0 - exp(-veil * 190.0 / max(h + 0.03, 0.03));
		col = mix(col, veil_color + sun_color * (exp(-sang * 5.0) * 0.16 + exp(-sang * 16.0) * 0.14) * sun_vis, lost);
	}
	COLOR = col;
}
