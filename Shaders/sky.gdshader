// A storybook sky: a soft gradient from the hazy horizon to a deeper zenith, a round sun with a warm glow that hugs the
// horizon at sunrise / sunset, soft puffy clouds on a curved layer high above (lit from the sun's side, with silver
// linings, getting smaller and flatter toward the horizon and fading into its haze), and at night round twinkling
// stars and a moon. DayNight.cs sets the uniforms (ten times a second); the 3D clouds (Clouds.cs) share sky_common.
// Everything is smooth noise on an integer hash, so it stays continuous at any distance.
shader_type sky;

#include "res://Shaders/sky_common.gdshaderinc"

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
uniform vec3 light_dir = vec3(0.3, 0.85, 0.4);	// what lights the clouds: the sun, or the moon at night
uniform float cloudiness = 0.5;
uniform vec2 cloud_offset = vec2(0.0);		// the wind's drift, in layer units (DayNight)
uniform float sky_clock = 0.0;				// seconds, wrapped (twinkling)

// The cloud layer: a shell at height 1 over a small stylised planet (radius 8), so the distance along a ray is 1 at the
// zenith and ~4 at the horizon.
const float PLANET = 8.0;

// a slow, low-frequency warp keeps the shapes organic
vec2 cloud_warp(vec2 p) {
	return p + (vec2(hw_vnoise(p * 0.45 + vec2(3.1, 7.7)), hw_vnoise(p * 0.45 + vec2(11.3, 1.9))) - 0.5) * 0.9;
}

// positive inside a cloud: big soft clusters made of round billows (cellular noise) with small billows on top.
// billow is low in the creases between the billows.
float cloud_shape(vec2 q, float detail, float bias, out float billow) {
	float big = hw_vnoise(q * 0.6) * 0.65 + hw_vnoise(q * 1.4 + 4.0) * 0.35;
	float puff = 1.0 - hw_cells(q * 2.4);
	float fine = detail > 0.0 ? mix(0.64, 1.0 - hw_cells(q * 5.5 + 9.0), detail) : 0.64;	// LOD keeps the mean (0.64)
	billow = puff * 0.65 + fine * 0.35;
	return big * 1.1 + puff * 0.6 + fine * 0.2 - bias;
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
	float sun_vis = smoothstep(-0.1, 0.02, sun.y) * day;
	float disc = 1.0 - smoothstep(0.029, 0.034, sang);
	col = mix(col, sun_color * 1.7, disc * sun_vis * above);
	col += sun_color * (exp(-sang * 22.0) * 0.4 + exp(-sang * 6.0) * 0.08) * sun_vis * above;

	// night: stars and a moon with soft grey seas
	if (night > 0.01) {
		if (h > -0.02 && !AT_CUBEMAP_PASS) col += stars(d) * night * smoothstep(0.0, 0.3, h);
		float mang = sqrt(2.0 * max(1.0 - dot(d, moon), 0.0));
		float mdisc = (1.0 - smoothstep(0.034, 0.038, mang)) * above;
		vec3 mx = normalize(cross(moon, vec3(0.0, 1.0, 0.0)));
		vec3 my = cross(mx, moon);
		vec2 muv = vec2(dot(d, mx), dot(d, my)) / 0.036;
		float seas = hw_vnoise(muv * 1.6 + 3.0) * 0.6 + hw_vnoise(muv * 3.4 + 8.0) * 0.4;
		vec3 mcol = mix(vec3(1.0, 0.97, 0.88), vec3(0.64, 0.67, 0.8), smoothstep(0.42, 0.68, seas));
		mcol *= 0.82 + 0.18 * sqrt(max(1.0 - dot(muv, muv), 0.0));
		col = mix(col, mcol * 1.05, mdisc * night);
		col += vec3(0.55, 0.65, 1.0) * (exp(-mang * 25.0) * 0.22 + exp(-mang * 5.0) * 0.06) * night * above;
	}

	// clouds
	if (h > -0.03) {
		float rh = PLANET * h;
		float t = sqrt(rh * rh + 2.0 * PLANET + 1.0) - rh;	// distance to the layer along the ray
		vec2 q = cloud_warp(d.xz * t + cloud_offset);
		float detail = 1.0 - smoothstep(2.0, 3.7, t);
		// fewer, smaller clouds far away, so the horizon stays clear for the 3D clouds
		float bias = 1.4 - cloudiness * 0.55 + smoothstep(1.6, 4.0, t) * 0.12;
		float billow;
		float dens = cloud_shape(q, detail, bias, billow);
		float a = smoothstep(0.0, 0.13, dens);
		if (a > 0.001) {
			// one tap toward the light: from the light's side (projected on the layer) and from "above", which near the
			// horizon is the far side of a cloud (its top on screen): lit tops and sun-facing sides, shaded bases
			vec2 l = light_dir.xz;
			float ll = length(l);
			l = ll > 0.001 ? l / ll : vec2(0.0);
			vec2 tap = l * (0.35 + 0.4 * (1.0 - max(light_dir.y, 0.0))) + d.xz * 0.75;
			float b2;
			float side = AT_CUBEMAP_PASS ? dens : cloud_shape(q + tap * 0.07, detail * 0.5, bias, b2);
			float thick = smoothstep(0.06, 0.42, dens);
			float lit = clamp(0.6 + (dens - side) * 7.0, 0.0, 1.0);
			float crease = 1.0 - smoothstep(0.3, 0.75, billow);
			// (looking up we see the clouds' bases: their thick middles darker)
			float shade = clamp((1.0 - lit) + crease * (0.38 - 0.2 * night) + thick * (0.12 + 0.3 * max(h, 0.0)), 0.0, 1.0);
			vec3 cc = mix(cloud_lit, cloud_shade, shade);
			// silver linings: the thin edges glow, most toward the light
			float toward = pow(max(dot(d, normalize(light_dir)), 0.0), 6.0);
			cc += cloud_rim * (1.0 - thick) * (0.12 + 0.9 * toward);
			// far clouds sink into the horizon haze
			cc = mix(cc, base, smoothstep(1.5, 4.0, t) * 0.6);
			a *= 1.0 - smoothstep(3.3, 4.1, t);
			col = mix(col, cc, a * 0.97);
		}
	}
	COLOR = col;
}
