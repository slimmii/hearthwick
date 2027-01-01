// The ring of a climber's or a diver's breath (UI/BreathRing.cs): drawn once as a square, and told how much is left.
shader_type canvas_item;

uniform vec4 back : source_color = vec4(0.17, 0.11, 0.07, 0.6);
uniform vec4 rim : source_color = vec4(1.0, 0.97, 0.9, 0.9);
uniform vec4 tint : source_color = vec4(1.0);
uniform float level = 1.0;
uniform bool bubble = false;
// (half the square, in the interface's units)
uniform float half_size = 26.0;

const float R = 17.0;

// How much of a pixel a line of this width round a circle covers.
float line(float d, float r, float width, float px) { return clamp((width * 0.5 - abs(d - r)) / px + 0.5, 0.0, 1.0); }

vec4 over(vec4 under, vec3 c, float a) {
	float all = a + under.a * (1.0 - a);
	return vec4(all > 0.0 ? (c * a + under.rgb * under.a * (1.0 - a)) / all : c, all);
}

void fragment() {
	vec2 p = (UV * 2.0 - 1.0) * half_size;
	float px = max(fwidth(p.x), 1e-4), d = length(p);
	vec4 o = over(vec4(0.0), back.rgb, back.a * line(d, R, 10.0, px));
	// (from the top, the way a clock goes)
	float left = 1.0;
	if (level < 0.999) {
		float at = atan(p.x, -p.y);
		if (at < 0.0) at += TAU;
		left = clamp((level * TAU - at) * d / px + 0.5, 0.0, 1.0) * clamp(at * d / px + 0.5, 0.0, 1.0);
	}
	o = over(o, tint.rgb, tint.a * left * line(d, R, 6.5, px));
	o = over(o, rim.rgb, rim.a * 0.55 * line(d, R + 5.6, 1.2, px));
	if (bubble) {
		o = over(o, rim.rgb, 0.8 * line(length(p - vec2(-1.5, 1.5)), 4.2, 1.4, px));
		vec2 q = p - vec2(-2.6, 0.4);
		o = over(o, rim.rgb, 0.8 * line(length(q), 1.6, 1.1, px) * step(q.x, 0.0) * step(q.y, 0.0));
	}
	COLOR = o;
}
