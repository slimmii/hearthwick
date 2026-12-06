// The campfire's flames (Campfire/CampfireMeshes.cs): faceted tongues, unshaded and bright enough to catch the glow,
// licked about by height. Each vertex carries its tongue's phase in UV.x and how far up the tongue it is (0 foot .. 1
// tip) in UV.y: the foot stays put, the tip sways and stretches, each tongue to its own beat. Colours come in sRGB, like
// every vertex colour of the game.
shader_type spatial;
render_mode unshaded, cull_back, shadows_disabled;

uniform float glow = 1.7;
uniform float speed = 1.0;

vec3 srgb_to_linear(vec3 c) {
	return mix(c / 12.92, pow((c + vec3(0.055)) / 1.055, vec3(2.4)), step(vec3(0.04045), c));
}

void vertex() {
	float h = UV.y;
	float ph = UV.x * 6.2832;
	float t = TIME * speed;
	float k = h * h;
	// side to side, a slow sway and a quick flutter
	VERTEX.x += (sin(t * 4.7 + ph + VERTEX.y * 5.0) * 0.045 + sin(t * 11.3 + ph * 3.0) * 0.018) * k;
	VERTEX.z += (cos(t * 4.1 + ph * 1.7 + VERTEX.y * 4.0) * 0.045 + cos(t * 9.7 + ph * 2.3) * 0.018) * k;
	// up and down: the tongue leaps and sinks
	float lick = 1.0 + 0.2 * sin(t * 6.1 + ph * 4.0) + 0.09 * sin(t * 14.3 + ph * 9.0);
	VERTEX.y *= mix(1.0, lick, h);
}

void fragment() {
	vec3 c = srgb_to_linear(COLOR.rgb);
	float f = clamp(abs(dot(NORMAL, VIEW)), 0.0, 1.0);
	float beat = 0.92 + 0.08 * sin(TIME * 17.0 + UV.x * 40.0);
	ALBEDO = c * glow * mix(0.85, 1.15, f) * beat;
}
