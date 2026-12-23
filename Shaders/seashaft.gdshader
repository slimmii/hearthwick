// Shafts of daylight standing down through deep water (Nereids/PalaceShafts.cs). A vertex lies on the shaft's axis and is moved
// out sideways, across the way one looks at it, so a shaft has a width from everywhere. UV.x: which side (0, 1), UV.y: how far
// down (0 at the surface); UV2.x: half its width at the top, UV2.y: a phase; NORMAL: the axis, downward. They come and go
// slowly, each at its own pace, as the waves over them do.
shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;

global uniform float hw_time;
uniform vec4 tint : source_color = vec4(0.45, 0.95, 0.8, 1.0);
uniform float strength = 0.0;
// how thick the water is (the fog's density)
uniform float murk = 0.04;
varying float seen;

void vertex() {
	vec3 at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz, axis = normalize(mat3(MODEL_MATRIX) * NORMAL);
	vec3 to = CAMERA_POSITION_WORLD - at, across = cross(axis, to);
	float far = length(to), l = length(across);
	at += across / max(l, 0.001) * (UV.x * 2.0 - 1.0) * UV2.x * (1.0 + 0.7 * UV.y);
	VERTEX = (inverse(MODEL_MATRIX) * vec4(at, 1.0)).xyz;
	float t = hw_time * 0.23 + UV2.y * 6.2832, come = 0.55 + 0.45 * sin(t) * sin(t * 0.61 + UV2.y * 11.0);
	// (looked at along its axis there is nothing of it to see, nor right before one's eyes)
	seen = come * smoothstep(0.1, 0.45, l / max(far, 0.001)) * smoothstep(3.0, 12.0, far) * exp(-far * murk * 0.8);
}

void fragment() {
	float x = UV.x * 2.0 - 1.0;
	float side = 1.0 - x * x;
	// finer rays within it
	float rays = 0.72 + 0.28 * sin(x * 7.0 + UV2.y * 40.0 + hw_time * 0.5) * sin(x * 13.0 - UV2.y * 23.0 - hw_time * 0.37);
	ALBEDO = tint.rgb;
	ALPHA = clamp(strength * seen * side * side * rays * smoothstep(0.0, 0.08, UV.y) * (1.0 - smoothstep(0.35, 1.0, UV.y)), 0.0, 1.0);
}
