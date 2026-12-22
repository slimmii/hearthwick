// The rain's drops (Skies/Rain.cs): they fall fast and straight, slanting with the wind and its gusts. Where one meets the
// heightfield laid round the camera (the ground, a roof, a tree) it stays for a moment as a splash. CUSTOM.y tells the
// drawing (rain.gdshader): 0 while it falls, then how far the splash is, up to 1. TRANSFORM's y is the way it falls.
shader_type particles;

uniform vec3 box = vec3(15.0, 7.0, 15.0);
uniform vec3 wind = vec3(1.0, 0.0, 0.0);
uniform float speed = 11.0;
const float SPLASH = 0.3;

float rnd(uint x) {
	x = ((x >> 16u) ^ x) * 0x45d9f3bu;
	x = ((x >> 16u) ^ x) * 0x45d9f3bu;
	x = (x >> 16u) ^ x;
	return float(x) / 4294967295.0;
}

void start() {
	uint s = (NUMBER + 1u) * 2654435761u + RANDOM_SEED;
	vec3 p = (vec3(rnd(s), rnd(s + 1u), rnd(s + 2u)) * 2.0 - 1.0) * box;
	float r = rnd(s + 3u);
	p += EMISSION_TRANSFORM[3].xyz;
	float gust = 1.0 + 0.45 * sin(TIME * 0.7 + p.x * 0.05) * sin(TIME * 0.31 + p.z * 0.06);
	VELOCITY = wind * gust + vec3(0.0, -speed * mix(0.85, 1.2, r), 0.0);
	TRANSFORM = mat4(vec4(1.0, 0.0, 0.0, 0.0), vec4(normalize(VELOCITY), 0.0), vec4(0.0, 0.0, 1.0, 0.0), vec4(p, 1.0));
	CUSTOM = vec4(r, 0.0, 0.0, rnd(s + 4u));
	COLOR = vec4(1.0, 1.0, 1.0, 0.0);
	USERDATA1 = vec4(0.0);	// x: its age
}

void process() {
	USERDATA1.x += DELTA;
	float age = USERDATA1.x;
	if (CUSTOM.y > 0.0) {
		CUSTOM.y += DELTA / SPLASH;
		VELOCITY = vec3(0.0);
		COLOR.a = 1.0;
		if (CUSTOM.y >= 1.0) ACTIVE = false;
	} else if (COLLIDED) {
		// (one that starts inside something, or is blown into a wall, is gone)
		if (age < 0.05 || COLLISION_DEPTH > 0.2 + speed * 2.0 * DELTA) ACTIVE = false;
		TRANSFORM[3].xyz += COLLISION_NORMAL * COLLISION_DEPTH;
		VELOCITY = vec3(0.0);
		CUSTOM.y = 0.001;
	} else {
		COLOR.a = smoothstep(0.0, 0.12, age) * (1.0 - smoothstep(LIFETIME - 0.15, LIFETIME, age));
	}
}
