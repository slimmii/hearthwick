// The light of the record keeper's rings (Records/RingNode.cs), added on top of the scene. `kind`: 0 the veil in a hoop (a quad,
// its light drawn to the rim), 1 a column or a low wall of light (a cylinder; UV.y 0 at its top, 0.5 at its foot), 2 the sparks that fly out of
// a hoop somebody rode through (a quad). `burst`: how far that is gone, 0 to 1.
shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;

global uniform float hw_time;
uniform int kind = 0;
uniform vec4 tint : source_color = vec4(1.0, 0.78, 0.3, 1.0);
uniform float strength = 1.0;
uniform float burst = 0.0;
// the column: so many metres of distance make it as wide again (0: it stays as it is), and it is clear before one's eyes
uniform float widen = 0.0;
varying float far;

float hash(float n) { return fract(sin(n * 91.345) * 47453.5453); }

void vertex() {
	far = distance((MODEL_MATRIX * vec4(0.0, VERTEX.y, 0.0, 1.0)).xyz, CAMERA_POSITION_WORLD);
	if (widen > 0.0) VERTEX.xz *= 1.0 + far / widen;
}

void fragment() {
	float a = 0.0;
	if (kind == 0) {
		vec2 p = UV * 2.0 - 1.0;
		float d = length(p), turn = atan(p.y, p.x);
		// slow swirls toward the rim, and a soft edge
		float swirl = 0.6 + 0.4 * sin(turn * 5.0 + d * 7.0 - hw_time * 1.7) * sin(turn * 3.0 - d * 5.0 + hw_time * 1.1);
		a = (0.07 + 0.5 * pow(d, 5.0)) * swirl * (1.0 - smoothstep(0.96, 1.0, d));
		a *= 1.0 + 6.0 * burst * (1.0 - burst);
	} else if (kind == 1) {
		float face = abs(dot(NORMAL, VIEW));
		float low = clamp(UV.y * 2.0, 0.0, 1.0);
		a = face * face * low * low * (widen > 0.0 ? smoothstep(6.0, 40.0, far) : 0.75 + 0.25 * sin(hw_time * 2.4));
	} else {
		vec2 p = UV * 2.0 - 1.0;
		for (int i = 0; i < 26; i++) {
			float n = float(i), t = 6.2832 * (n + hash(n)) / 26.0;
			float go = 0.45 + burst * (0.15 + 0.4 * hash(n + 7.0));
			vec2 q = abs(p - vec2(cos(t), sin(t)) * go - vec2(0.0, 0.16 * burst * burst));
			float s = 0.05 * (0.5 + hash(n + 3.0));
			// a four-pointed star
			a += clamp(1.0 - (sqrt(q.x / s) + sqrt(q.y / s)), 0.0, 1.0) * 2.0;
		}
		a *= 1.0 - burst;
	}
	ALBEDO = tint.rgb;
	ALPHA = clamp(a * strength, 0.0, 1.0);
}
