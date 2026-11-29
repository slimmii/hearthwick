// Fireflies (and other tiny glows): a camera-facing quad with a soft round glow, added on top of the scene, blinking
// slowly on its own phase (INSTANCE_CUSTOM.x) and faded in by INSTANCE_CUSTOM.y (0..1, e.g. with the night).
shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;

uniform vec4 glow : source_color = vec4(1.0, 0.86, 0.35, 1.0);
uniform float blink_speed = 1.3;

varying float v_bright;

void vertex() {
	// billboard: keep the instance's position, face the camera
	MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0], INV_VIEW_MATRIX[1], INV_VIEW_MATRIX[2], MODEL_MATRIX[3]);
	float b = sin(TIME * blink_speed + INSTANCE_CUSTOM.x * 6.2832);
	v_bright = smoothstep(-0.2, 0.9, b) * INSTANCE_CUSTOM.y;
}

void fragment() {
	float d = length(UV - vec2(0.5)) * 2.0;
	float core = smoothstep(0.35, 0.0, d);
	float halo = smoothstep(1.0, 0.0, d);
	vec3 c = glow.rgb * (core * 2.2 + halo * halo * 0.6) * v_bright;
	ALBEDO = c;
	ALPHA = clamp(core + halo * 0.5, 0.0, 1.0) * v_bright;
}
