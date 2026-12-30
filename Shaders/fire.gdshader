// Every flame that is part of a larger mesh: on hearths, stoves, forges and candles, in the dwarves' chandeliers (MeshBuilder.Flames
// marks its vertices). A house's furniture is one mesh, turned and set down anywhere, so a flame cannot know its foot from where it is:
//   COLOR.a  how high the tongue is, in metres (0: a coal, which breathes but does not move)
//   UV.y     how far up the tongue (0 foot .. 1 tip)
//   UV.x     the tongue's own beat (0..1); 1 more for a flame that lies flat on something, which only moves along it
// Unshaded and bright enough to catch the glow. The campfires one lights have a shader of their own (flame.gdshader).
shader_type spatial;
render_mode unshaded, cull_back, shadows_disabled;

uniform float glow = 1.5;

vec3 srgb_to_linear(vec3 c) {
	return mix(c / 12.92, pow((c + vec3(0.055)) / 1.055, vec3(2.4)), step(vec3(0.04045), c));
}

void vertex() {
	float h = UV.y, tall = COLOR.a, ph = fract(UV.x) * 6.2832, k = h * h;
	// (a small flame flutters faster than a large one)
	float t = TIME * mix(1.35, 0.95, clamp(tall * 2.0, 0.0, 1.0));
	vec3 move = vec3(
		sin(t * 4.7 + ph + h * 2.6) * 0.13 + sin(t * 11.3 + ph * 3.0 + h * 4.0) * 0.055,
		0.17 * sin(t * 6.1 + ph * 4.0) + 0.08 * sin(t * 14.3 + ph * 9.0),
		cos(t * 4.1 + ph * 1.7 + h * 2.2) * 0.13 + cos(t * 9.7 + ph * 2.3) * 0.055) * k * tall;
	if (UV.x >= 1.0) move -= NORMAL * dot(move, NORMAL);
	VERTEX += move;
}

void fragment() {
	vec3 c = srgb_to_linear(COLOR.rgb);
	float f = clamp(abs(dot(NORMAL, VIEW)), 0.0, 1.0);
	float flame = step(0.002, COLOR.a), ph = fract(UV.x) * 40.0;
	float beat = 0.93 + 0.07 * sin(TIME * 17.0 + ph) + 0.05 * sin(TIME * 7.3 + ph * 2.0);
	float coal = 0.62 + 0.22 * sin(TIME * 1.7 + ph) + 0.1 * sin(TIME * 4.3 + ph * 3.0);
	// (bright at the foot; a warm flame reddens towards its tip, the sea's green one only deepens)
	vec3 tip = c.r > c.b ? vec3(0.95, 0.42, 0.2) : vec3(0.5, 0.72, 0.75);
	c *= mix(vec3(1.0), mix(vec3(1.1), tip, smoothstep(0.1, 1.0, UV.y)), flame);
	ALBEDO = c * glow * mix(0.85, 1.15, f) * mix(coal, beat, flame);
}
