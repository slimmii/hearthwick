// The marker and the cracks on a block of the mine (Dwarves/MineFeature.Digging.cs): drawn over the rock, whose lumps stand out of the
// block's own plane, but not over whoever stands before it.
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, depth_test_disabled, cull_disabled, shadows_disabled, fog_disabled;

uniform vec4 tint : source_color = vec4(1.0);
uniform float lumps = 0.22;   // how far the rock may stand before it, metres
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest, repeat_disable;

void fragment() {
	vec4 view = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, texture(depth_tex, SCREEN_UV).r, 1.0);
	float before = -VERTEX.z + view.z / view.w;
	if (before > lumps) discard;
	ALBEDO = tint.rgb;
	ALPHA = tint.a;
}
