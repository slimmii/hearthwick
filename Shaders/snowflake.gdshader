// The snowfall's flakes (World/Snowfall.cs): each one falls at its own terminal speed (a snowflake is all drag, so it
// is at that speed almost at once), drifts with the wind and its gusts, and swings round a small helix on the way
// down, the way real flakes flutter. Where it meets the ground, a roof, a tree or a hat (the heightfield the feature
// lays round the camera) it lies still and melts away over a few seconds. A flake that starts out inside something
// (under a canopy, below a hill) is never shown, and one that drifts into a wall is gone.
shader_type particles;

/// Half the size of the slab the flakes start in, round the emitter.
uniform vec3 box = vec3(20.0, 10.0, 20.0);
/// The air they drift with, m/s.
uniform vec3 wind = vec3(0.4, 0.0, -0.1);
/// The slowest and the fastest flake's fall, m/s.
uniform vec2 fall = vec2(0.7, 1.35);
uniform vec2 size = vec2(0.55, 1.5);
/// Seconds a flake lies on the ground before it has melted (each one 0.6 to 1.4 times that).
uniform float melt = 4.5;

float rnd(uint x)
{
	x = ((x >> 16u) ^ x) * 0x45d9f3bu;
	x = ((x >> 16u) ^ x) * 0x45d9f3bu;
	x = (x >> 16u) ^ x;
	return float(x) / 4294967295.0;
}

float flake_size(float r) { return mix(size.x, size.y, fract(r * 5.713)); }

void start()
{
	uint s = (NUMBER + 1u) * 2654435761u + RANDOM_SEED;
	vec3 p = (vec3(rnd(s), rnd(s + 1u), rnd(s + 2u)) * 2.0 - 1.0) * box;
	float r = rnd(s + 3u);
	float k = flake_size(r);
	TRANSFORM = mat4(vec4(k, 0.0, 0.0, 0.0), vec4(0.0, k, 0.0, 0.0), vec4(0.0, 0.0, k, 0.0), vec4(EMISSION_TRANSFORM[3].xyz + p, 1.0));
	// x: where on its helix it starts, y: its age, z: the age it landed at (0 while it falls), w: its own random number
	USERDATA1 = vec4(rnd(s + 4u) * 6.2832, 0.0, 0.0, r);
	CUSTOM = vec4(rnd(s + 5u) * 6.2832, 0.0, 0.0, 0.0); // (x: the billboard's turn)
	COLOR = vec4(1.0, 1.0, 1.0, 0.0);
	VELOCITY = vec3(wind.x, -mix(fall.x, fall.y, r), wind.z);
}

void process()
{
	vec4 d = USERDATA1;
	d.y += DELTA;
	float r = d.w;
	if (d.z == 0.0) {
		if (COLLIDED) {
			// started inside something, or blown into a wall: not a flake that lands
			if (d.y < 0.4 || COLLISION_DEPTH > 0.35) ACTIVE = false;
			else {
				d.z = d.y;
				TRANSFORM[3].xyz += COLLISION_NORMAL * COLLISION_DEPTH;
			}
			VELOCITY = vec3(0.0);
		} else {
			float v = mix(fall.x, fall.y, r);
			float w = mix(3.0, 6.5, fract(r * 13.71));  // how fast it swings round (rad/s)
			float a = mix(0.03, 0.12, fract(r * 7.31)); // and how wide (m)
			float th = w * d.y + d.x;
			vec3 p = TRANSFORM[3].xyz;
			float gust = 1.0 + 0.5 * sin(TIME * 0.55 + p.x * 0.045 + p.z * 0.03) * sin(TIME * 0.19 + p.z * 0.04 + 1.7);
			VELOCITY = wind * gust + vec3(cos(th), 0.0, sin(th * 0.9)) * (a * w) + vec3(0.0, -v * (1.0 + 0.15 * sin(th * 0.5)), 0.0);
		}
	} else {
		VELOCITY = vec3(0.0);
	}
	// in softly, out softly; a landed flake shrinks as it melts
	float alpha = smoothstep(0.0, 0.8, d.y) * (1.0 - smoothstep(LIFETIME - 1.2, LIFETIME, d.y));
	float k = flake_size(r);
	if (d.z > 0.0) {
		float m = (d.y - d.z) / (melt * mix(0.6, 1.4, fract(r * 3.17)));
		alpha *= 1.0 - smoothstep(0.35, 1.0, m);
		k *= 1.0 - 0.45 * clamp(m, 0.0, 1.0);
		if (m >= 1.0) ACTIVE = false;
	}
	TRANSFORM[0].xyz = vec3(k, 0.0, 0.0);
	TRANSFORM[1].xyz = vec3(0.0, k, 0.0);
	TRANSFORM[2].xyz = vec3(0.0, 0.0, k);
	COLOR.a = alpha;
	USERDATA1 = d;
}
