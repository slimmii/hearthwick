// Paints the clouds into a panorama (Skies/CloudDome.cs), a few tiles of it a frame: a march along each ray through a layer
// of billows (3D noise, Skies/Model/CloudNoise.cs) heaped up where the map says a cloud stands, with a shorter march toward
// the sun (or the moon) from every step, so the clouds shade themselves: bright cauliflower tops, soft blue hollows, dark
// flat undersides, rims that shine when the light is behind them. It writes no colours but how much there is of each
// light, and the sky (sky.gdshader) puts in the hour's: r the sun's, g the sky's, b how much of the cloud is lost in the
// haze of the distance (all three times a), a how much of the sky it covers.
shader_type canvas_item;
render_mode unshaded, blend_disabled;

#include "res://Shaders/clouds.gdshaderinc"

uniform sampler2D map_tex : filter_linear_mipmap, repeat_enable;
uniform sampler3D shape_tex : filter_linear_mipmap, repeat_enable;
uniform sampler3D detail_tex : filter_linear_mipmap, repeat_enable;
// the panorama before this one, to smooth out the grain of the march
uniform sampler2D last_tex : filter_linear, repeat_enable;
uniform float keep = 0.0;			// how much of it stays
uniform vec2 last_moved = vec2(0.0);	// how far the clouds have drifted since
uniform vec2 pano = vec2(2048.0, 512.0);
uniform vec2 drift = vec2(0.0);		// metres
uniform vec3 light_dir = vec3(0.3, 0.8, 0.4);
uniform float cover = 0.45;			// 0 a clear sky .. 1 closed
uniform float deck = 0.0;			// 0 heaps with sky between them .. 1 one flat grey deck
uniform float heavy = 0.0;			// how dark and full of rain they hang
uniform float wisps = 0.5;			// the thin ice clouds far above
uniform int steps = 64;
uniform int light_steps = 6;
uniform int turn = 0;				// changes from one panorama to the next: another grain

const float MAP_METRES = 9600.0;
const float SHAPE_METRES = 1500.0;
const float DETAIL_METRES = 360.0;
const float THICK = 0.03;			// how much a metre of the densest cloud takes out of the light

varying vec2 at;

void vertex() { at = (MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy; }

float hash(vec2 p) {
	uvec2 v = uvec2(p) * 1664525u + 1013904223u;
	v.x += v.y * 1664525u; v.y += v.x * 1664525u; v = v ^ (v >> 16u); v.x += v.y * 1664525u;
	return float((v.x ^ (v.x >> 16u)) >> 8u) / 16777216.0;
}

// How dense the cloud is at p, h (0..1) of the way up the layer; lod: how coarsely to read the billows; fine: with their
// smallest ones. deep: how high the cloud heaps over this spot (0..1), for the light that gets down to its underside.
float dens(vec3 p, float h, float lod, float fine, out float deep) {
	deep = 0.0;
	vec2 q = p.xz - drift;
	vec2 m = textureLod(map_tex, q / MAP_METRES, lod * 0.5).rg;
	float c = clamp((m.r - (1.0 - cover)) / 0.5, 0.0, 1.0);
	if (c <= 0.0) return 0.0;
	// a heap: highest over the middle of where it stands, its foot on the flat base
	float top = (0.3 + 0.7 * m.g) * c * (1.7 - 0.7 * c);
	top = mix(top, 0.36 + 0.3 * m.g, deck);
	deep = top;
	float body = smoothstep(0.0, 0.035, h) * (1.0 - smoothstep(top * 0.1, top + 0.05, h));
	body *= mix(smoothstep(0.0, 0.25, c), 1.0, deck);
	if (body <= 0.01) return 0.0;
	// (the noise lies askew: level, the rows of its texels would show as stripes in far clouds, which one looks through
	// along them. By a turn that brings it round again where the drift does, CloudDome.Round)
	vec3 b = vec3(q.x - 0.5 * p.y, p.y + 0.5 * q.x + 0.25 * q.y, q.y - 0.25 * p.y);
	float d = textureLod(shape_tex, b / SHAPE_METRES, lod).r - (1.0 - body);
	if (d <= -0.02) return 0.0;
	if (fine > 0.0) {
		// the small billows stand out of the big ones like a cauliflower's; at the foot they fray into wisps
		float f = textureLod(detail_tex, b / DETAIL_METRES, lod).r;
		f = mix(1.0 - f, f, smoothstep(0.02, 0.16, h));
		d -= (0.75 - f) * 0.42 * fine * (1.0 - smoothstep(0.15, 0.7, d));
	}
	return clamp(d * 4.0, 0.0, 1.0);
}

// How much of the sun gets to p through the cloud: three rounds of scattering, each carrying the light deeper and softer.
float sun_at(vec3 p, float h, float lod, float fine, float grain) {
	float tau = 0.0, s = 24.0, at_m = 24.0 * (grain - 0.75), deep;
	for (int i = 0; i < light_steps; i++) {
		at_m += s;
		float hh = h + at_m * light_dir.y / CLOUD_DEEP;
		if (hh > 1.0) break;
		tau += dens(p + light_dir * at_m, hh, lod + 0.3 * float(i), i < 2 ? fine : 0.0, deep) * s;
		s *= 1.8;
	}
	tau *= THICK;
	return exp(-tau) * 0.6 + exp(-tau * 0.25) * 0.27 + exp(-tau * 0.06) * 0.13;
}

void fragment() {
	vec2 uv = at / pano;
	vec3 d = pano_dir(uv);
	float up = max(d.y, 0.0);
	float t = cloud_shell(up, CLOUD_BASE), end = cloud_shell(up, CLOUD_BASE + CLOUD_DEEP);
	end = min(end, t + 14000.0);
	float toward = max(dot(d, light_dir), 0.0);
	float pixel = 1.0 / pano.x * TAU;
	float grain = fract(hash(floor(at)) + float(turn) * 0.618034);
	float lod = 0.0, deep;
	float stride = CLOUD_DEEP * 1.3 / float(steps);
	// (off by up to a whole of the long strides out there, or their ends would show as stripes in the far clouds)
	t += max(stride, t * 0.014) * 2.0 * grain;
	float through = 1.0, sun = 0.0, sky = 0.0, far = 0.0, seen = 0.0, into = 0.0;
	bool inside = false;
	int empty = 0;
	for (int i = 0; i < steps * 2; i++) {
		if (t > end || through < 0.012) break;
		float h = (cloud_height(up, t) - CLOUD_BASE) / CLOUD_DEEP;
		vec3 p = vec3(d.x * t, h * CLOUD_DEEP, d.z * t);
		lod = clamp(log2(t * pixel / (SHAPE_METRES / 64.0)) + 0.5, 0.0, 3.0);
		float wide = max(stride, t * 0.014);
		if (!inside) {
			// (outside the clouds in long strides; back again where one begins)
			if (dens(p, h, lod, 0.0, deep) > 0.0) { inside = true; empty = 0; into = 0.0; t -= wide * 2.0; }
			t += wide * 2.0;
			if (inside) t -= wide * 1.6 * (0.8 + 0.4 * grain);
			continue;
		}
		// (short steps at its face, where all the light is; longer ones the deeper in)
		float step_m = clamp(max(11.0, t * pixel * 1.3) + into * 26.0, 0.0, wide) * (0.85 + 0.3 * fract(grain + float(i) * 0.618034));
		float fine = 1.0 - smoothstep(6000.0, 11000.0, t);
		float n = dens(p, h, lod, fine, deep);
		if (n > 0.0) {
			empty = 0;
			float tau = n * THICK * step_m;
			float lost = 1.0 - exp(-tau);
			into += tau;
			float light = sun_at(p, h, lod, fine, fract(grain * 7.13 + float(i) * 0.618034));
			// (the sky's light comes from above: the more cloud there is over it, the less gets down to an underside)
			float over = max(deep - h, 0.0);
			float under = mix(1.0, 0.25, smoothstep(0.0, 0.5, over)) * (1.0 - 0.3 * n * smoothstep(0.0, 1.5, into));
			float w = through * lost;
			sun += w * light;
			sky += w * under;
			far += w * (1.0 - exp(-t / 7500.0));
			through *= 1.0 - lost;
		} else {
			step_m = wide * 0.5;
			if (++empty > 6) inside = false;
		}
		t += step_m;
	}
	seen = 1.0 - through;
	// the light behind a cloud shines round its rims
	float rim = pow(toward, 5.0) * 0.55 + pow(toward, 40.0) * 1.2;
	sun *= 1.0 + rim * (1.0 - 0.72 * seen);
	vec4 c = vec4(sun, sky, far, seen);
	c.rg *= mix(vec2(1.0), vec2(0.62, 0.7), heavy);

	// far above them, thin streaks of ice
	if (wisps > 0.0 && seen < 0.99) {
		float ti = cloud_shell(up, 4200.0);
		vec2 q = d.xz * ti - drift * 0.55;
		vec2 bend = textureLod(map_tex, q / 61000.0, 1.0).rg - 0.5;
		q += bend * 5200.0;
		vec2 s = vec2(dot(q, vec2(0.94, 0.34)) / 21000.0, dot(q, vec2(-0.34, 0.94)) / 5200.0);
		float w = textureLod(map_tex, s, 1.0).g * 0.6 + textureLod(map_tex, s * vec2(2.3, 3.1) + 0.37, 1.0).g * 0.4;
		float where = textureLod(map_tex, q / 47000.0 + 0.21, 2.0).r;
		float a = smoothstep(0.42, 0.95, w) * smoothstep(0.35, 0.8, where) * wisps * 0.55;
		a *= 1.0 - seen;
		c += vec4(a * (0.92 + rim * 0.6), a, a * (1.0 - exp(-ti / 22000.0)), a);
	}
	if (keep > 0.0) {
		vec2 was = pano_uv(pano_then(d, last_moved));
		was.y = clamp(was.y, 0.5 / pano.y, 1.0 - 0.5 / pano.y);
		c = mix(c, textureLod(last_tex, was, 0.0), keep);
	}
	COLOR = c;
}
