// A shell of the fireworks (Projects/FireworksNode.cs). Every star is a streak turned to the camera between where it is and where it just
// was, so nothing is kept from one frame to the next: all follows from `age`, the seconds since the shell opened. VERTEX: the way a star
// flies (its length: how fast); UV.x -1 .. 1 across the streak, UV.y 0 tail, 1 head; UV2.x the star's own dice, UV2.y 1 for the flash in the
// middle. climb = 1: the shell on its way up instead, `age` 0 .. 1 of the way from the mortar (the origin) to `top`, UV2.x how far behind.
shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;

uniform float climb = 0.0;
uniform vec3 top = vec3(0.0, 40.0, 0.0);
uniform float age = 0.0;
uniform float life = 2.4;
uniform float size = 14.0;
uniform float drag = 2.2;
uniform float weight = 1.2;
uniform float trail = 0.12;
uniform float wide = 0.13;
uniform float sparkle = 0.0;
uniform float power = 1.0;
uniform vec3 hue : source_color = vec3(1.0, 0.8, 0.4);
uniform vec3 hue2 : source_color = vec3(1.0, 1.0, 1.0);
varying vec3 tint;
varying float bright;

vec3 flown(vec3 dir, float t) {
	float e = (1.0 - exp(-drag * t)) / (1.0 - exp(-drag * 2.5));
	return dir * size * e - vec3(0.0, weight * (t - (1.0 - exp(-drag * t)) / drag), 0.0) * (0.85 + 0.3 * length(dir));
}

vec3 risen(float s) { s = clamp(s, 0.0, 1.0); return top * (1.0 - (1.0 - s) * (1.0 - s)); }

void vertex() {
	vec3 head, tail;
	float w = wide, dice = UV2.x;
	if (climb > 0.5) {
		float s = age - dice * 0.22;
		head = risen(s) + vec3(sin(dice * 91.0), -3.0 * dice, cos(dice * 57.0)) * dice * 0.8;
		tail = head - normalize(top) * mix(2.2, 0.4, dice);
		bright = (dice < 0.01 ? 1.6 : 1.1 * (1.0 - dice)) * step(0.0, s) * step(0.0, age);
		tint = mix(vec3(1.0, 0.75, 0.4), vec3(1.0, 0.42, 0.12), dice);
		w = mix(0.34, 0.12, dice);
	} else if (UV2.y > 0.5) {
		head = vec3(0.0); tail = vec3(0.0);
		bright = 0.75 * exp(-age * 11.0);
		tint = mix(vec3(1.0), hue, 0.4);
		w = size * 0.55;
	} else {
		float t = max(age, 0.0);
		head = flown(VERTEX, t); tail = flown(VERTEX, max(t - trail * (1.0 + 0.8 * t), 0.0));
		float left = 1.0 - t / (life * (0.78 + 0.22 * fract(dice * 13.7)));
		float blink = sparkle > 0.0 ? mix(1.0, step(0.45, fract(sin(floor(t * 22.0) * 12.9 + dice * 78.2) * 43758.5)) * 1.9, smoothstep(0.35, 0.6, 1.0 - left) * sparkle) : 1.0;
		bright = smoothstep(0.0, 0.42, left) * blink * (0.75 + 1.1 * exp(-t * 3.0));
		tint = mix(mix(vec3(1.0, 0.97, 0.9), hue, smoothstep(0.02, 0.22, t)), hue2, smoothstep(0.42, 0.75, 1.0 - left));
		w *= 0.65 + 0.35 * left;
	}
	vec3 a = (MODELVIEW_MATRIX * vec4(tail, 1.0)).xyz, b = (MODELVIEW_MATRIX * vec4(head, 1.0)).xyz;
	// (far off a star is never thinner than about a pixel: it gets dimmer instead)
	float least = -b.z * 0.0019, thick = max(w, least);
	bright *= power * clamp(w / least, 0.35, 1.0);
	vec2 along = b.xy - a.xy;
	along = length(along) > 0.0001 ? normalize(along) : vec2(0.0, 1.0);
	vec3 p = mix(a, b, UV.y);
	p.xy += vec2(-along.y, along.x) * UV.x * thick + along * (UV.y * 2.0 - 1.0) * thick;
	VERTEX = (inverse(MODELVIEW_MATRIX) * vec4(p, 1.0)).xyz;
	if (bright < 0.004) VERTEX = vec3(0.0);
}

void fragment() {
	// (antialiased edges read a little past them: a power of what is below nothing would be no number)
	float across = clamp(1.0 - abs(UV.x), 0.0, 1.0), end = smoothstep(0.0, 0.35, UV.y) * (1.0 - smoothstep(0.8, 1.0, UV.y));
	float core = across * across * (0.55 + 0.45 * across);
	if (climb < 0.5 && size * 0.55 > 0.0 && UV2.y > 0.5) { float r = length(vec2(UV.x, UV.y * 2.0 - 1.0)); core = pow(max(0.0, 1.0 - r), 3.0); end = 1.0; }
	ALBEDO = (tint * core * 4.2 + vec3(1.0) * pow(across, 8.0) * 0.45 * (UV2.y > 0.5 ? 0.0 : 1.0)) * bright * mix(0.25, 1.0, UV.y) * end;
}
