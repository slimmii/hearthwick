// Sparkles and streaks of magic (Player/BecomeFx.cs): unshaded, tinted and faded by the MultiMesh instance colour (which
// Godot multiplies into COLOR), whiter and brighter where a face looks at the camera, and bright enough to catch the
// glow. Colours come in sRGB, like every vertex colour of the game.
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;

uniform float glow = 1.3;

vec3 srgb_to_linear(vec3 c) {
	return mix(c / 12.92, pow((c + vec3(0.055)) / 1.055, vec3(2.4)), step(vec3(0.04045), c));
}

void fragment() {
	float f = clamp(abs(dot(NORMAL, VIEW)), 0.0, 1.0);
	vec3 c = srgb_to_linear(COLOR.rgb);
	c = mix(c, vec3(1.0), pow(f, 6.0) * 0.3);
	ALBEDO = c * glow * mix(0.8, 1.4, f);
	ALPHA = COLOR.a;
}
