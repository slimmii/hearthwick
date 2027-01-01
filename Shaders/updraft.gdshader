// A column of rising air of the gliding contest (Soaring/UpdraftNode.cs): threads of light that wind upward round an open cylinder, soft at
// both its ends and where one sees its side on, so it reads as air and not as glass. `core`: 1 the thin shaft in its middle that is seen from
// afar. `gone`: how far it is spent, 0 to 1 (the threads shoot up and fade). UV.y is 0 at its top and 1 at its foot (the caps are left out).
shader_type spatial;
render_mode unshaded, blend_mix, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;

global uniform float hw_time;
uniform float core = 0.0;
uniform vec4 warm : source_color = vec4(1.0, 0.84, 0.42, 1.0);
uniform vec4 pale : source_color = vec4(1.0, 0.98, 0.9, 1.0);
instance uniform float gone = 0.0;
instance uniform float next = 0.0;
varying float far;

float hash(float n) { return fract(sin(n * 91.345) * 47453.5453); }

void vertex() {
	far = distance((MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xz, CAMERA_POSITION_WORLD.xz);
	// (the shaft stays as wide as one can see)
	if (core > 0.5) VERTEX.xz *= 1.0 + far / 90.0;
}

void fragment() {
	// (a cylinder's wall without its caps: the upper half of the texture)
	float up = 1.0 - clamp(UV.y * 2.0, 0.0, 1.0);
	float ends = smoothstep(0.0, 0.22, up) * (1.0 - smoothstep(0.72, 1.0, up));
	float face = abs(dot(NORMAL, VIEW));
	float a;
	vec3 c = mix(warm.rgb, pale.rgb, 0.25 + 0.5 * next);
	if (core > 0.5) {
		a = ends * face * face * (0.3 + 0.35 * next) * smoothstep(60.0, 200.0, far) * (1.0 - smoothstep(1500.0, 2300.0, far));
	} else {
		float speed = 0.16 + 0.5 * gone, thread = 0.0;
		for (int i = 0; i < 3; i++) {
			float n = float(i), lanes = 9.0 + 4.0 * n;
			// each thread leans round the column and has its own pace
			float x = UV.x * lanes + up * (5.0 + 2.0 * n) * (mod(n, 2.0) < 0.5 ? 1.0 : -1.0), lane = floor(x);
			float h = hash(mod(lane, lanes) + 17.0 * n), y = fract(up * (1.6 + h) - hw_time * (speed + 0.14 * h) + h * 7.0);
			float line = 1.0 - smoothstep(0.03, 0.14 + 0.1 * h, abs(fract(x) - 0.5));
			thread += line * smoothstep(0.0, 0.5, y) * (1.0 - smoothstep(0.5, 1.0, y)) * (0.5 + 0.5 * h);
		}
		// (a little haze between them, more where one looks along the wall)
		a = ends * (thread * 0.75 + 0.05 + 0.12 * (1.0 - face)) * (0.55 + 0.45 * next) * (1.0 - smoothstep(520.0, 760.0, far));
	}
	// (up close, and from inside it, it is a breath of light: whoever flies through sees where they go)
	if (core < 0.5) a *= mix(0.3, 1.0, smoothstep(12.0, 70.0, length(VERTEX)));
	ALBEDO = c;
	ALPHA = clamp(a * (1.0 - gone), 0.0, 0.85);
}
