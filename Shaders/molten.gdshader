// The molten metal that runs out of the forges of Emberhold into the gorge (Dwarves/HoldMeshes.Throne.cs: Molten): bright
// where it is hot, a darker skin that tears and drifts along with it. UV.x: how far from its middle (0..1, cooler at its
// edges), UV.y: how far along it, metres; COLOR.a: how much of it falls (it runs faster and stretches), COLOR.r 0: it lies in
// the basin. Always lit.
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled;

uniform float glow = 1.5;
varying vec3 at;

float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float noise(vec2 p) {
	vec2 i = floor(p), f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x), mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
}

void vertex() { at = VERTEX; }

void fragment() {
	float fall = COLOR.a;
	// (along the stream; in the basin it drifts slowly outwards from where it comes in)
	float along = UV.y - TIME * mix(0.9, 3.2, fall);
	vec2 q = vec2(at.x * 0.9, along * mix(0.7, 0.3, fall));
	vec2 pool = at.xz * 0.55 + vec2(sin(TIME * 0.11), -TIME * 0.12);
	vec2 p = COLOR.r < 0.5 ? pool : q;
	float n = 0.62 * noise(p * 1.6) + 0.38 * noise(p * 4.1 + 7.0);
	float heat = n - 0.32 * smoothstep(0.45, 1.0, UV.x) + 0.12 * fall;
	vec3 skin = vec3(0.16, 0.018, 0.004), red = vec3(0.9, 0.13, 0.01), hot = vec3(1.0, 0.42, 0.06), white = vec3(1.0, 0.8, 0.32);
	vec3 c = mix(skin, red, smoothstep(0.2, 0.36, heat));
	c = mix(c, hot, smoothstep(0.36, 0.55, heat));
	c = mix(c, white, smoothstep(0.6, 0.82, heat));
	ALBEDO = c * glow;
}
