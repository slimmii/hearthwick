shader_type canvas_item;
// Play streamed (Scripts/Stream/PlayScreen.cs): a picture out of the video, its brightness and its two colours in textures of their own,
// put together to what is on the screen. bt601, full: how the video's colours were written (Shared/VideoLib.cs, Picture).
uniform sampler2D tex_y : filter_linear, repeat_disable;
uniform sampler2D tex_u : filter_linear, repeat_disable;
uniform sampler2D tex_v : filter_linear, repeat_disable;
uniform bool bt601 = true;
uniform bool full = false;

void fragment() {
	float y = texture(tex_y, UV).r;
	vec2 c = vec2(texture(tex_u, UV).r, texture(tex_v, UV).r) - 128.0 / 255.0;
	if (!full) {
		y = (y - 16.0 / 255.0) * 255.0 / 219.0;
		c *= 255.0 / 224.0;
	}
	float kr = bt601 ? 0.299 : 0.2126;
	float kb = bt601 ? 0.114 : 0.0722;
	float r = y + 2.0 * (1.0 - kr) * c.y;
	float b = y + 2.0 * (1.0 - kb) * c.x;
	float g = (y - kr * r - kb * b) / (1.0 - kr - kb);
	COLOR = vec4(clamp(vec3(r, g, b), 0.0, 1.0), 1.0);
}
