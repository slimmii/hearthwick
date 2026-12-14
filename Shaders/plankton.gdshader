// Plankton that lights up behind a mermaid, and the glow round her (Diving/MermaidGlow.cs): soft round specks of light
// turned to the camera, added to what is behind them and lost in the water with the distance. COLOR the light and how
// strong it is, INSTANCE_CUSTOM.x a speck's phase, .y how much it twinkles; back (metres) sets it behind its middle, so a
// glow lies round a figure and not over it.
shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;

global uniform float hw_time;
uniform float back = 0.0;
// the water's thickness for this light (it carries further than what it falls on)
uniform float fade = 0.03;
// a small bright core (a speck) or all soft (a glow)
uniform float core = 1.0;

varying float seen;

vec3 srgb_to_linear(vec3 c) {
	return mix(c / 12.92, pow((c + vec3(0.055)) / 1.055, vec3(2.4)), step(vec3(0.04045), c));
}

void vertex() {
	float size = length(MODEL_MATRIX[0].xyz);
	vec4 mid = VIEW_MATRIX * vec4(MODEL_MATRIX[3].xyz, 1.0);
	float d = length(mid.xyz);
	float tw = mix(1.0, 0.35 + 0.65 * pow(0.5 + 0.5 * sin(hw_time * (3.0 + 4.0 * fract(INSTANCE_CUSTOM.x * 7.3)) + INSTANCE_CUSTOM.x * 6.2832), 2.0), INSTANCE_CUSTOM.y);
	seen = exp(-d * fade) * tw * smoothstep(0.25, 0.9, d);
	mid.xyz += normalize(mid.xyz) * back;
	POSITION = PROJECTION_MATRIX * vec4(mid.xyz + vec3(VERTEX.xy * size, 0.0), 1.0);
}

void fragment() {
	float r = length(UV - 0.5) * 2.0;
	float soft = pow(clamp(1.0 - r, 0.0, 1.0), 2.5);
	float k = mix(soft, soft * 0.7 + 1.6 * smoothstep(0.45, 0.1, r), core);
	ALBEDO = srgb_to_linear(COLOR.rgb) * COLOR.a * k * seen;
}
