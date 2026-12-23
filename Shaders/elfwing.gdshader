// An elf's wings (CharacterParts.Elf.cs, BuildElfWings): thin and clear, with veins and a rim, a rainbow's colours running over them as
// they turn, shining a little of themselves by night. UV.x is how far along the wing, UV.y how far across it.
shader_type spatial;
render_mode unshaded, blend_mix, cull_disabled, depth_draw_never, shadows_disabled;

global uniform float hw_night;
global uniform vec4 hw_sky;

float line(float d, float w) { float a = fwidth(d) + 0.0005; return 1.0 - smoothstep(w, w + a * 1.5, abs(d)); }

void fragment() {
	float t = UV.x, v = UV.y;
	// the veins: along it, fanning out from the root, and a net between them
	float fan = 0.35 + 0.65 * smoothstep(0.0, 0.5, t), vein = 0.0;
	vein = max(vein, line(v - 0.30 * fan, 0.012));
	vein = max(vein, line(v - 0.55 * fan, 0.012));
	vein = max(vein, line(v - 0.80 * fan, 0.010));
	float cell = fract(t * 8.0 + 0.5 * floor(v / 0.27) + v * 0.8) - 0.5;
	vein = max(vein, 0.7 * line(cell, 0.035));
	float rim = max(line(v, 0.045), line(v - 1.0, 0.045));
	rim = max(rim, smoothstep(0.94, 0.99, t));
	float f = abs(dot(NORMAL, VIEW)), h = t * 0.9 + v * 0.35 + f * 0.9;
	vec3 film = 0.62 + 0.38 * cos(TAU * (vec3(h) + vec3(0.0, 0.33, 0.67)));
	vec3 c = mix(film, vec3(0.80, 0.95, 1.0), 0.45);
	float lit = max(0.35, max(hw_sky.r, hw_sky.b)) * mix(0.9, 1.25, hw_night);
	ALBEDO = mix(c, vec3(0.93, 1.0, 1.0), max(vein, rim) * 0.7) * min(lit, 1.1);
	ALPHA = clamp(0.20 + 0.22 * pow(1.0 - f, 2.0) + 0.42 * vein + 0.6 * rim, 0.0, 0.9);
}
