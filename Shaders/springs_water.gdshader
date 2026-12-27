// The hot springs' water (Projects/ProjectMeshes.Springs.cs). The pool: turquoise, clear by the rim (COLOR.r: 0 in the middle, 1 at the
// edge) and milky deeper in, with ripples going out from where the spring falls in. The falls (falls = 1): sheets, UV.x across, UV.y down
// them, COLOR.r a phase of its own, COLOR.g how long the sheet is; white strands run down them.
shader_type spatial;
render_mode cull_disabled, depth_draw_never, shadows_disabled, specular_schlick_ggx;

global uniform float hw_time;
global uniform float hw_night;
uniform float falls = 0.0;
varying vec3 vcol;

float hash(vec2 p) {
	p = fract(p * vec2(0.1031, 0.1030));
	p += dot(p, p.yx + 33.33);
	return fract((p.x + p.y) * p.y);
}

float noise(vec2 p) {
	vec2 i = floor(p), f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x), mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
}

void vertex() { vcol = COLOR.rgb; }

void fragment() {
	float t = mod(hw_time, 900.0);
	if (falls > 0.5) {
		float s = t * 2.6 - UV.y * vcol.g * 1.6, x = UV.x + vcol.r * 7.3;
		float n = noise(vec2(x * 9.0, s * 1.7)) * 0.6 + noise(vec2(x * 27.0, s * 4.0)) * 0.4;
		float strand = smoothstep(0.35, 0.72, n), side = abs(UV.x - 0.5) * 2.0;
		ALBEDO = mix(vec3(0.33, 0.68, 0.70), vec3(0.93, 0.98, 1.0), 0.3 + 0.7 * strand);
		ROUGHNESS = 0.35;
		ALPHA = (0.55 + 0.4 * strand) * (1.0 - smoothstep(0.65 + 0.3 * n, 1.0, side)) * smoothstep(0.0, 0.05, UV.y);
	} else {
		vec2 p = UV, from = p - vec2(0.0, 1.9);
		float d = length(from), k = d * 7.0 - t * 5.0;
		float ring = sin(k + 1.5 * noise(p * 2.0)) * exp(-d * 0.55);
		float a = noise(p * 2.3 + vec2(t * 0.22, t * 0.11)), c = noise(p * 4.1 - vec2(t * 0.17, t * 0.26));
		vec2 slope = from / max(d, 0.05) * cos(k) * exp(-d * 0.55) * 0.16 + vec2(a - 0.5, c - 0.5) * 0.3;
		NORMAL = normalize((VIEW_MATRIX * vec4(normalize(vec3(-slope.x, 1.0, -slope.y)), 0.0)).xyz);
		float edge = smoothstep(0.7, 1.0, vcol.r), foam = smoothstep(0.75, 0.0, d) * (0.5 + 0.5 * noise(p * 9.0 + t)) + smoothstep(0.955, 1.0, vcol.r + 0.05 * (a - 0.5)) * 0.4;
		vec3 body = mix(vec3(0.16, 0.52, 0.55), vec3(0.42, 0.78, 0.74), edge);
		body += 0.07 * smoothstep(0.62, 0.9, a + 0.25 * ring);
		ALBEDO = mix(body, vec3(0.94, 0.98, 1.0), clamp(foam, 0.0, 0.85));
		// (warm light comes up from the bed by night)
		EMISSION = vec3(0.03, 0.13, 0.13) * hw_night;
		ROUGHNESS = 0.12;
		SPECULAR = 0.5;
		ALPHA = clamp(mix(0.74, 0.5, edge) + foam, 0.0, 0.95);
	}
}
