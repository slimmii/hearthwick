// Falling water: what the queens of Pearlspire pour from their shells into the sea (Nereids/PalaceCascades.cs), and the falls of
// the mountains' brooks (World/BrooksFeature.cs): a sheet that lies along
// its fall. UV.x runs across it (0 .. 1), UV.y is how long that bit of it has been falling (0 at the lip, 1 at the sea), so
// a streak in it that is moved on by the clock falls as fast as water does. Smooth and glassy at the lip, it breaks up into
// white strands on the way. UV2.x: which of the sheets, one behind the other; UV2.y: seconds in all.
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;

global uniform float hw_time;
global uniform float hw_night;
global uniform vec4 hw_sky;
// how far it billows (metres)
uniform float billow = 0.7;

float hash(vec2 p) {
	p = fract(p * vec2(0.1031, 0.1030));
	p += dot(p, p.yx + 33.33);
	return fract((p.x + p.y) * p.y);
}

float noise(vec2 p) {
	vec2 i = floor(p), f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x), mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
}

void vertex() {
	// (it billows a little, the more the longer it falls)
	float s = hw_time - UV.y * UV2.y;
	VERTEX += NORMAL * billow * UV.y * sin(s * 2.3 + UV.x * 9.0 + UV2.x * 2.0) * sin(s * 1.1 + UV.x * 4.0);
}

void fragment() {
	// (when this bit of the water left the lip: it stays the same bit all the way down)
	float s = mod(hw_time - UV.y * UV2.y, 900.0), x = UV.x + UV2.x * 7.31, broken = smoothstep(0.02, 0.75, UV.y);
	float n = noise(vec2(x * 13.0, s * 2.6)) * 0.6 + noise(vec2(x * 41.0, s * 6.5)) * 0.4;
	float strand = smoothstep(0.22 + 0.2 * broken, 0.62 + 0.1 * broken, n);
	float side = abs(UV.x - 0.5) * 2.0, edge = 1.0 - smoothstep(0.62 + 0.3 * n, 1.0, side);
	float foam = mix(0.25 + 0.6 * strand, 0.75 + 0.25 * strand, broken);
	vec3 light = hw_sky.rgb * 1.05 + vec3(0.16, 0.24, 0.27) * hw_night * 0.5;
	ALBEDO = mix(vec3(0.22, 0.58, 0.66), vec3(0.93, 0.98, 1.0), foam) * light;
	ALPHA = edge * mix(0.78 + 0.2 * strand, 0.2 + 0.78 * strand, broken) * smoothstep(0.0, 0.012, UV.y) * (UV2.x > 0.5 ? 0.6 : 1.0);
}
