// A shaft of light standing down through the dark (the dwarves' halls: the daylight that falls onto the First Anvil). An open
// cone, seen through: brightest where one looks through most of it, gone at its rim and toward its foot. UV.y: 0 at the top,
// 1 at the foot.
shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;

global uniform float hw_time;
uniform vec4 tint : source_color = vec4(1.0, 0.93, 0.78, 1.0);
uniform float strength = 0.2;

void fragment() {
	float side = abs(dot(normalize(NORMAL), normalize(VIEW)));
	float rays = 0.8 + 0.2 * sin(UV.x * 44.0 + hw_time * 0.13) * sin(UV.x * 81.0 - hw_time * 0.09);
	ALBEDO = tint.rgb;
	ALPHA = clamp(strength * side * side * rays * smoothstep(0.0, 0.05, UV.y) * (1.0 - 0.8 * UV.y), 0.0, 1.0);
}
