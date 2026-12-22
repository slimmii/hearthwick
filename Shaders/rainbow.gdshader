// A rainbow (Skies/Rainbow.cs): a ring round the point opposite the sun, some hundred metres off, so it stands in front of the
// clouds and the mountains and comes down on the fields. Red outside, violet inside, the sky a little lighter within it, and
// a fainter one turned about outside it.
shader_type spatial;
render_mode unshaded, fog_disabled, cull_disabled, specular_disabled, shadows_disabled, depth_draw_never, blend_mix, skip_vertex_transform;

uniform vec3 middle = vec3(0.0, -0.2, -1.0);	// the way to the ring's middle, a unit vector
uniform float strength = 0.0;
uniform vec3 light : source_color = vec3(1.0);
uniform float away = 760.0;

// radians from the middle: where the ring's mesh runs, the bow and the second one
const float FROM = 0.42, TO = 1.0;
const float BOW = 0.675, WIDE = 0.082;
const float SECOND = 0.875, SECOND_WIDE = 0.1;

varying vec3 ray;

void vertex() {
	vec3 side = normalize(cross(middle, vec3(0.0, 1.0, 0.0)));
	vec3 over = cross(side, middle);
	float a = (UV.x - 0.5) * 4.2, off = mix(FROM, TO, UV.y);
	ray = middle * cos(off) + (over * cos(a) + side * sin(a)) * sin(off);
	VERTEX = (VIEW_MATRIX * vec4(CAMERA_POSITION_WORLD + ray * away, 1.0)).xyz;
	NORMAL = vec3(0.0, 0.0, 1.0);
}

// 0 violet .. 1 red
vec3 hue(float r) {
	vec3 c = mix(vec3(0.36, 0.1, 0.85), vec3(0.08, 0.3, 1.0), smoothstep(0.08, 0.27, r));
	c = mix(c, vec3(0.08, 0.8, 0.3), smoothstep(0.27, 0.47, r));
	c = mix(c, vec3(1.0, 0.86, 0.1), smoothstep(0.47, 0.64, r));
	c = mix(c, vec3(1.0, 0.36, 0.05), smoothstep(0.64, 0.8, r));
	return mix(c, vec3(0.95, 0.07, 0.1), smoothstep(0.8, 0.95, r));
}

void fragment() {
	vec3 d = normalize(ray);
	float off = acos(clamp(dot(d, middle), -1.0, 1.0));
	float r = (off - BOW) / WIDE, q = (off - SECOND) / SECOND_WIDE;
	float one = smoothstep(0.0, 0.3, r) * smoothstep(1.0, 0.74, r);
	float two = smoothstep(0.0, 0.35, q) * smoothstep(1.0, 0.65, q) * 0.24;
	float within = 0.13 * smoothstep(FROM, BOW, off) * (1.0 - smoothstep(BOW, BOW + 0.02, off));
	vec3 c = one >= two ? hue(clamp(r, 0.0, 1.0)) : hue(clamp(1.0 - q, 0.0, 1.0));
	float a = max(one * 0.62, two);
	c = mix(vec3(1.0), c, a / max(a + within, 1e-4));
	// (brightest toward its feet)
	a = (a + within * (1.0 - one)) * mix(1.0, 0.72, smoothstep(0.05, 0.6, d.y));
	ALBEDO = c * light;
	ALPHA = clamp(a * strength, 0.0, 1.0);
}
