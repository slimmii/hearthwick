// A drop of rain (Skies/Rain.cs; raindrop.gdshader moves it): while it falls a thin streak along its fall that faces the
// camera, pale at the ends; where it has landed a small crown of droplets that jump up and out.
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled, skip_vertex_transform;

uniform vec4 tint : source_color = vec4(0.85, 0.9, 1.0, 0.34);
uniform float streak = 0.62;		// how long a drop's streak is, metres
uniform float width = 0.0055;
uniform float crown = 0.14;

varying flat float landed;
varying flat float seed;
varying float pale;

void vertex() {
	landed = INSTANCE_CUSTOM.y;
	seed = INSTANCE_CUSTOM.x;
	vec3 at = MODEL_MATRIX[3].xyz;
	vec3 to_eye = CAMERA_POSITION_WORLD - at;
	float far = length(to_eye);
	vec3 p;
	if (landed <= 0.0) {
		vec3 dir = MODEL_MATRIX[1].xyz;
		vec3 side = normalize(cross(dir, to_eye / far) + vec3(1e-4, 0.0, 0.0));
		// (never thinner than about a pixel: farther off it is paler instead)
		float w = max(width, far * 0.0011);
		pale = width / w * smoothstep(1.2, 4.0, far);
		p = at + side * VERTEX.x * w * 2.0 + dir * VERTEX.y * streak * (0.7 + 0.6 * seed);
	} else {
		vec3 side = normalize(cross(vec3(0.0, 1.0, 0.0), to_eye / far) + vec3(1e-4, 0.0, 0.0));
		float s = crown * (0.7 + 0.7 * seed);
		pale = 1.0 - smoothstep(10.0, 18.0, far);
		p = at + side * VERTEX.x * s * 2.0 + vec3(0.0, (VERTEX.y + 0.5) * s, 0.0);
	}
	VERTEX = (VIEW_MATRIX * vec4(p, 1.0)).xyz;
	NORMAL = normalize((VIEW_MATRIX * vec4(to_eye, 0.0)).xyz);
}

void fragment() {
	float a;
	if (landed <= 0.0) {
		float x = abs(UV.x - 0.5) * 2.0;
		a = (1.0 - x * x) * smoothstep(0.0, 0.35, UV.y) * smoothstep(1.0, 0.8, UV.y);
	} else {
		// (across -1 .. 1, up 0 .. 1; the droplets fly up and out, and round the foot runs a ring one sees nearly edge on)
		vec2 p = vec2(UV.x * 2.0 - 1.0, 1.0 - UV.y);
		a = 0.0;
		for (int i = 0; i < 5; i++) {
			float k = (float(i) - 2.0) / 2.0 + (fract(seed * 7.3 + float(i) * 0.37) - 0.5) * 0.4;
			vec2 q = vec2(k * landed * 0.8, 0.06 + (0.6 + 0.4 * fract(seed * 13.7 + float(i) * 0.61)) * 3.4 * landed * (1.0 - landed));
			a += (1.0 - smoothstep(0.02, 0.075, length((p - q) * vec2(1.0, 0.6)))) * 0.8;
		}
		float ring = length(vec2(p.x, (p.y - 0.1) * 4.5)) - landed * 0.85;
		a += (1.0 - smoothstep(0.02, 0.13, abs(ring))) * 0.42;
		a = min(a, 1.0) * (1.0 - landed) * 1.3;
	}
	ALBEDO = tint.rgb;
	ALPHA = clamp(a * tint.a * pale * COLOR.a, 0.0, 1.0);
}
