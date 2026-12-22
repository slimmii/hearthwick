// The minimap's sheet (UI/Minimap.cs): the world's painted map cut round and turned with the camera. The graphics card looks up
// where on the sheet each pixel lies, so all the game sends a frame is where one stands and which way the camera looks.
shader_type canvas_item;
render_mode unshaded;

uniform sampler2D sheet : filter_linear, repeat_disable;
uniform vec4 view = vec4(0.5, 0.5, 0.0, -1.0);	// xy: where one stands, on the sheet; zw: the way the camera looks (east, south)
uniform vec2 span = vec2(0.1);					// how far the rim is from the middle, on the sheet

void fragment() {
	vec2 s = UV * 2.0 - 1.0;	// from the middle, 1 at the rim, y down
	float r = length(s);
	// (to the right on the ground is (-look.y, look.x); up on the minimap is the way the camera looks)
	vec2 ground = vec2(-view.w * s.x - view.z * s.y, view.z * s.x - view.w * s.y);
	COLOR = vec4(texture(sheet, view.xy + ground * span).rgb, 1.0 - smoothstep(1.0 - fwidth(r), 1.0, r));
}
