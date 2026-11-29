// Shared by the sky (sky.gdshader) and the 3D clouds (clouds.gdshader): an integer hash, smooth value / cellular noise
// and the sky's base colour, so the clouds' haze matches the sky behind them exactly.
//
// The hash is integer (PCG2D) on integer lattice coordinates: neighbouring cells always agree on their shared corners,
// so the noise is continuous at any distance (a sin() hash on large inputs breaks into visible blocks).

uvec2 hw_pcg2d(uvec2 v) {
	v = v * 1664525u + 1013904223u;
	v.x += v.y * 1664525u;
	v.y += v.x * 1664525u;
	v = v ^ (v >> 16u);
	v.x += v.y * 1664525u;
	v.y += v.x * 1664525u;
	v = v ^ (v >> 16u);
	return v;
}

float hw_hash1(ivec2 c) { return float(hw_pcg2d(uvec2(c)).x >> 8u) * (1.0 / 16777216.0); }

vec2 hw_hash2(ivec2 c) { return vec2(hw_pcg2d(uvec2(c)) >> 8u) * (1.0 / 16777216.0); }

// value noise 0..1 with quintic fade (no creases along the lattice)
float hw_vnoise(vec2 p) {
	vec2 i = floor(p), f = p - i;
	vec2 u = f * f * f * (f * (f * 6.0 - 15.0) + 10.0);
	ivec2 c = ivec2(i);
	float a = hw_hash1(c), b = hw_hash1(c + ivec2(1, 0));
	float d = hw_hash1(c + ivec2(0, 1)), e = hw_hash1(c + ivec2(1, 1));
	return mix(mix(a, b, u.x), mix(d, e, u.x), u.y);
}

// soft cellular noise: ~0 at the cells' feature points, ~1 between them (smooth minimum, so billows meet in soft creases)
float hw_cells(vec2 p) {
	vec2 i = floor(p), f = p - i;
	ivec2 c = ivec2(i);
	float acc = 0.0;
	for (int y = -1; y <= 1; y++)
		for (int x = -1; x <= 1; x++) {
			ivec2 o = ivec2(x, y);
			vec2 r = vec2(o) + 0.15 + 0.7 * hw_hash2(c + o) - f;
			acc += exp(-7.0 * length(r));
		}
	return clamp(-log(acc) / 7.0, 0.0, 1.0);
}

// The sky without clouds, sun disc, moon or stars: a gradient from the hazy horizon to the deeper zenith, a warm glow
// around the sun (hugging the horizon, strongest at sunrise / sunset) and the ground colour below the horizon.
vec3 hw_sky_base(vec3 d, vec3 top, vec3 hor, vec3 ground, vec3 glow, float glow_amt, vec3 sun) {
	float h = d.y;
	float t = sqrt(clamp(h, 0.0, 1.0));
	vec3 c = mix(hor, top, smoothstep(0.0, 1.0, t));
	float sd = max(dot(d, sun), 0.0);
	float band = exp(-max(h, 0.0) * 4.0);
	float g = pow(sd, 4.0) * (0.2 + 0.8 * band) * 0.8 + pow(sd, 20.0) * 0.45;
	c = mix(c, glow, clamp(g * glow_amt, 0.0, 1.0));
	return mix(c, ground, smoothstep(0.0, -0.15, h));
}
