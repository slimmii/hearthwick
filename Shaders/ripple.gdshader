// Ripples on the water (WaterFx): a flat ring whose vertex alpha softens its edges, tinted and faded by the MultiMesh
// instance colour (which Godot multiplies into COLOR). Drawn after the water (render priority 1), dimmed at night.
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;

global uniform float hw_night;

vec3 srgb_to_linear(vec3 c) {
	return mix(c / 12.92, pow((c + vec3(0.055)) / 1.055, vec3(2.4)), step(vec3(0.04045), c));
}

void fragment() {
	ALBEDO = srgb_to_linear(COLOR.rgb) * mix(1.0, 0.22, hw_night);
	ALPHA = COLOR.a;
}
