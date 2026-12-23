// The water lilies of Mirror Lake (Moonlight/LilyMeshes.cs), all their lives in one mesh: a petal is a strip (UV.x its place round
// the flower, UV.y how far along it, UV2.x across it -1..1, UV2.y its whorl: 0 the green sepals .. 3 the innermost) bent along a
// curve between two shapes, shut round the bud and open. How far a flower is open follows from the hour alone (hours after
// midnight on the night of a full moon, else negative: Moonlight/Model/LilyNight.cs, Open: keep the two in step) and from how late
// this one is (INSTANCE_CUSTOM.x). Whorl 4 is the golden heart, small in the bud, which spreads as they open. At night the open
// ones shine softly, from the heart outward.
shader_type spatial;
render_mode specular_disabled, cull_disabled;

global uniform float hw_night;
global uniform float hw_time;
#include "res://Shaders/shade.gdshaderinc"
#include "res://Shaders/weather.gdshaderinc"

uniform float hours = -1.0;
uniform vec4 times = vec4(0.17, 0.16, 2.9, 3.2);   // how long one takes to open, how far the last is behind, when they shut, the end
uniform vec4 whorl_a[4];     // a petal's length, half its width, where it starts: how far out, how high
uniform vec4 whorl_b[4];     // open, how high it lies two thirds along and at its tip (times the length); shut, how far outside the others it lies
uniform vec3 foot_colour[4];
uniform vec3 tip_colour[4];
uniform vec3 back_colour[4];
uniform float glow = 0.55;
uniform float force = -1.0;  // (0..1: as far open as this, whatever the hour)

varying vec3 inner_side;
varying vec3 outer_side;
varying vec3 inward;          // in view space, the way a petal's inner side faces
varying float shine;
varying float share;
varying float sunny;
varying vec4 along;           // across the petal, along it, its whorl, how far it is open

float ease(float x) { x = clamp(x, 0.0, 1.0); return x * x * (3.0 - 2.0 * x); }

float opened(float late) {
	if (force >= 0.0) return force;
	if (hours <= 0.0 || hours >= times.w) return 0.0;
	return ease((hours - late * times.y) / times.x) * (1.0 - ease((hours - times.z - late * times.y) / times.x));
}

vec3 petal(int w, float az, float t, float u, float op) {
	float len = whorl_a[w].x, wide = whorl_a[w].y, r0 = whorl_a[w].z, y0 = whorl_a[w].w, f = whorl_b[w].z, m = 1.0 - t;
	vec2 p0 = vec2(r0, y0);
	vec2 p1 = p0 + len * mix(vec2(0.46 + f, 0.22), vec2(0.32, -0.02), op);
	vec2 p2 = p0 + len * mix(vec2(0.40 + f, 0.80), vec2(0.72, whorl_b[w].x), op);
	vec2 p3 = mix(vec2(0.015 + max(0.0, f), y0 + (1.02 - max(0.0, f)) * len), p0 + len * vec2(0.96, whorl_b[w].y), op);
	if (w == 0) {
		// shut, a sepal lies on the petals and ends below their tips (inside them its point would be hidden)
		p1 = mix(vec2(0.63, 0.22), p1, op); p2 = mix(vec2(0.555, 0.58), p2, op); p3 = mix(vec2(0.40, 0.81), p3, op);
	}
	vec2 q = m * m * m * p0 + 3.0 * m * m * t * p1 + 3.0 * m * t * t * p2 + t * t * t * p3;
	float half_wide = wide * pow(max(sin(PI * pow(clamp(t * 0.93 + 0.07, 0.0, 1.0), 0.82)), 0.0), 0.75) * (1.0 + 0.25 * (1.0 - op) * sin(PI * t));
	if (w == 0) half_wide *= 1.0 - 0.62 * t * t;     // (a sepal runs out in a point)
	float side = u * half_wide;
	// shut it lies round the bud; open it is a boat: its edges stand up
	float bend = mix(1.0, 0.35, op), th = side / max(q.x, 0.16) * bend;
	vec3 d = vec3(cos(az), 0.0, sin(az)), s = vec3(-d.z, 0.0, d.x);
	return d * (q.x * cos(th)) + s * (q.x * sin(th) + side * (1.0 - bend)) + vec3(0.0, q.y + op * u * u * half_wide * 0.42, 0.0);
}

void vertex() {
	float op = opened(INSTANCE_CUSTOM.x);
	// (open they breathe a little)
	op *= 0.985 + 0.015 * sin(hw_time * 0.9 + INSTANCE_CUSTOM.x * 20.0);
	int w = int(UV2.y + 0.5);
	vec3 n;
	along = vec4(UV2.x, UV.y, UV2.y, 1.0);
	if (w < 4) {
		// the outer ones first
		float o = ease((op - 0.10 * float(w)) / 0.70);
		VERTEX = petal(w, UV.x, UV.y, UV2.x, o);
		float t = clamp(UV.y, 0.04, 0.95);
		// (the inner side: along it by across it, which turns with it from up to in as it shuts)
		n = normalize(cross(petal(w, UV.x, t, UV2.x + 0.1, o) - petal(w, UV.x, t, UV2.x - 0.1, o), petal(w, UV.x, t + 0.03, UV2.x, o) - petal(w, UV.x, t - 0.03, UV2.x, o)));
		float k = pow(clamp(UV.y * 1.15 - 0.15, 0.0, 1.0), 1.3) + 0.12 * abs(UV2.x);
		inner_side = srgb_to_linear(mix(foot_colour[w], tip_colour[w], k) * COLOR.rgb);
		outer_side = srgb_to_linear(mix(back_colour[w], tip_colour[w], 0.35 * k) * mix(vec3(1.0), COLOR.rgb, w == 0 ? 0.3 : 1.0));
		along.w = o;
		shine = o * (1.0 - 0.75 * UV.y) * (w == 0 ? 0.25 : 1.0);
	} else {
		float o = ease((op - 0.35) / 0.6);
		VERTEX *= vec3(mix(0.3, 1.0, o), mix(0.4, 1.0, o), mix(0.3, 1.0, o));
		n = NORMAL;
		inner_side = outer_side = srgb_to_linear(COLOR.rgb);
		shine = 1.7 * o;
	}
	NORMAL = n;
	inward = (MODELVIEW_MATRIX * vec4(n, 0.0)).xyz;
	share = sky_share(normalize((MODEL_MATRIX * vec4(n, 0.0)).xyz).y);
	sunny = sun_through((MODEL_MATRIX * vec4(VERTEX, 1.0)).xz);
}

void fragment() {
	vec3 n = normalize(inward);
	bool inner = dot(n, VIEW) > 0.0;
	NORMAL = inner ? n : -n;
	vec3 c = inner ? inner_side : outer_side;
	if (along.z < 3.5) {
		// veins along it, running together at its tip (gone where they would be finer than a pixel); a sepal has ribs, and its
		// edges are pale with the pink of what it holds
		bool sepal = along.z < 0.5;
		float x = along.x * (sepal ? 2.0 : 4.0), fine = fwidth(x);
		float vein = (1.0 - smoothstep(0.05, 0.22 + fine, abs(fract(x) - 0.5))) * (1.0 - smoothstep(0.35, 0.9, fine)) * smoothstep(0.0, 0.15, along.y) * (1.0 - smoothstep(0.75, 1.0, along.y));
		if (sepal && inner) c = mix(vec3(0.05, 0.08, 0.03), c, smoothstep(0.0, 0.3, along.w));
		else if (sepal) {
			c = mix(c * mix(0.8, 1.35, along.y), c * vec3(1.6, 1.5, 1.4), 0.22 * vein);
			c = mix(c, vec3(0.50, 0.24, 0.27), 0.75 * smoothstep(0.80, 1.0, abs(along.x)));
		} else {
			c *= 1.0 - vec3(0.10, 0.24, 0.17) * vein * (inner ? 0.55 : 1.0);
			// (inside a bud it is dark: nothing pale through a chink)
			if (inner) c = mix(vec3(0.05, 0.08, 0.03), c, smoothstep(0.0, 0.3, along.w));
			else c = mix(vec3(0.10, 0.17, 0.06), c, smoothstep(0.08, 0.30, along.y));     // (green at the foot, as what holds them)
		}
	}
	float s = inner ? share : 1.0 - share, f = 1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0);
	ALBEDO = c;
	ROUGHNESS = 1.0;
	SPECULAR = 0.0;
	AO = sky_light(s);
	// (thin: seen from below they glow with what is in them)
	EMISSION = edge_light(c, s, f, 0.25) + c * glow * hw_night * shine * (inner ? 1.0 : 0.6);
}

void light() {
	// a petal is thin: some of the light falls through it
	float ndl = dot(NORMAL, LIGHT);
	float through = ATTENUATION * (LIGHT_IS_DIRECTIONAL ? sunny : 1.0);
	DIFFUSE_LIGHT += LIGHT_COLOR / PI * through * max(sun_light(ndl, 0.25, 0.6, 0.6), vec3(0.32) * smoothstep(0.0, 0.8, -ndl));
}
