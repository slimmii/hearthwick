// Little flying critters drawn as one MultiMesh (butterflies, birds): the toon look, tinted by the instance colour, and
// wings flapped in the vertex shader. A wing is every vertex farther than body_half from the body's axis (local x);
// it folds toward the body and rotates up and down around a hinge at |x| = body_half.
// INSTANCE_CUSTOM: x = flap amount (0 still .. 1), y = phase (0..1), z = speed factor, w = wing spread (0 folded .. 1).
shader_type spatial;
render_mode specular_disabled, cull_disabled;

global uniform float hw_night;

uniform float body_half = 0.02;
uniform float flap_speed = 14.0;
uniform float flap_angle = 0.9;
uniform float rest_angle = 0.15;
uniform float rim = 0.22;
uniform float wrap = 0.25;
uniform float softness = 0.6;

vec3 srgb_to_linear(vec3 c) {
	return mix(c / 12.92, pow((c + vec3(0.055)) / 1.055, vec3(2.4)), step(vec3(0.04045), c));
}

void vertex() {
	float ax = abs(VERTEX.x);
	if (ax > body_half) {
		float side = sign(VERTEX.x);
		float spread = mix(0.12, 1.0, INSTANCE_CUSTOM.w);
		float a = rest_angle + sin(TIME * flap_speed * (0.75 + INSTANCE_CUSTOM.z * 0.5) + INSTANCE_CUSTOM.y * 6.2832) * flap_angle * INSTANCE_CUSTOM.x;
		a = mix(1.2, a, INSTANCE_CUSTOM.w);   // folded wings lie up along the back
		float dx = (ax - body_half) * spread;
		float y = VERTEX.y;
		float ca = cos(a), sa = sin(a);
		VERTEX.x = side * (body_half + dx * ca - y * sa);
		VERTEX.y = dx * sa + y * ca;
		vec2 n = vec2(NORMAL.x * side, NORMAL.y);
		NORMAL.x = side * (n.x * ca - n.y * sa);
		NORMAL.y = n.x * sa + n.y * ca;
	}
}

void fragment() {
	vec3 c = srgb_to_linear(COLOR.rgb);
	ALBEDO = c;
	ROUGHNESS = 1.0;
	SPECULAR = 0.0;
	float f = 1.0 - clamp(abs(dot(NORMAL, VIEW)), 0.0, 1.0);
	EMISSION = ALBEDO * pow(f, 3.0) * rim;
}

void light() {
	float ndl = abs(dot(NORMAL, LIGHT));
	float lit = smoothstep(-wrap, -wrap + softness, ndl);
	DIFFUSE_LIGHT += LIGHT_COLOR / PI * ATTENUATION * lit;
}
