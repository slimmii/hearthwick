// A fish seen from the bank (Fishing/FishingFeature.cs): a soft dark shape just under the surface, its tail end swinging
// as it swims. One flat quad per fish (UV: x across, y from the nose to the tail), drawn after the water (render
// priority 1) just over its highest wave, like the ripples. The shape is drawn here, so its edges are soft like
// something under water.
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;

global uniform float hw_night;

// 0 gone .. 1 there (a fish comes up and goes down again)
instance uniform float fade = 1.0;
// where its tail is in its swing, and how hard it swims
instance uniform float wag_phase = 0.0;
instance uniform float wag = 1.0;
// the lanternfish (1): little lights along its side, lit by night
instance uniform float glow = 0.0;

varying vec2 p;

void vertex() {
	p = UV;
}

void fragment() {
	float t = p.y;                       // 0 at the nose .. 1 at the tips of the tail
	float sway = sin(wag_phase - t * 4.5) * 0.17 * t * t * (0.5 + 0.5 * wag);
	float x = (p.x - 0.5) * 2.0 - sway;  // -1 .. 1 across
	// the body: fat behind the head, thin toward the tail
	float bt = clamp(t / 0.8, 0.0, 1.0);
	float bw = 0.74 * pow(sin(bt * PI), 0.7) * mix(1.0, 0.4, bt);
	float body = smoothstep(0.0, 0.16, bw - abs(x)) * (1.0 - step(0.8, t));
	// the tail: a wedge opening out
	float tt = clamp((t - 0.7) / 0.3, 0.0, 1.0);
	float tw = 0.09 + 0.5 * tt;
	float tail = smoothstep(0.0, 0.14, tw - abs(x)) * step(0.7, t) * smoothstep(1.0, 0.93, t);
	float a = max(body, tail);
	vec3 col = vec3(0.01, 0.06, 0.11) * mix(1.0, 0.35, hw_night);
	float alpha = a * 0.8;
	// lights: three dots along the body
	float lit = glow * clamp(hw_night, 0.0, 1.0);
	if (lit > 0.0) {
		float dots = 0.0;
		for (int i = 0; i < 3; i++) {
			vec2 c = vec2(0.0, 0.22 + 0.17 * float(i));
			dots = max(dots, 1.0 - smoothstep(0.0, 0.11, length(vec2(x * 0.45, t - c.y))));
		}
		dots *= lit * (0.75 + 0.25 * sin(TIME * 3.0));
		col = mix(col, vec3(0.55, 0.95, 1.0), dots);
		alpha = max(alpha, dots * 0.9);
	}
	ALBEDO = col;
	ALPHA = alpha * fade;
}
