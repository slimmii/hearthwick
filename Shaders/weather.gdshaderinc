// What the weather does to the ground (Skies/WeatherFeature.cs sets it): the shadows of the clouds that stand over the valley,
// the same clouds as in the sky (they are read from the same map, Skies/CloudDome.cs), and the rain's wet, its puddles and its rings.
global uniform vec4 hw_weather;	// x how wet the ground is, y how hard it rains here, z how dark the clouds' shadows are, w the cloud cover
global uniform vec4 hw_cloud;	// xy where on the map the light over the world's middle comes through, z the map per metre
global uniform sampler2D hw_cloud_map : filter_linear_mipmap, repeat_enable;

// How much of the sun the clouds let through to a place. (Asked for a vertex, or a whole plant: their shadows are large and soft.)
float sun_through(vec2 xz) {
	if (hw_weather.z <= 0.0) return 1.0;
	float c = textureLod(hw_cloud_map, xz * hw_cloud.z + hw_cloud.xy, 1.5).r - (1.0 - hw_weather.w);
	return 1.0 - hw_weather.z * smoothstep(0.02, 0.24, c);
}

float hw_drop(vec2 c) {
	vec3 q = fract(vec3(c.xyx) * 0.1031);
	q += dot(q, q.yzx + 33.33);
	return fract((q.x + q.y) * q.z);
}

// The rings drops make on standing water, three sizes of cells of them, each with its own drop at its own time: -1 .. 1, a
// crest and the hollow behind it.
float rain_rings(vec2 p, float t) {
	float sum = 0.0;
	for (int i = 0; i < 3; i++) {
		vec2 q = p * (1.5 + 0.85 * float(i)) + float(i) * 17.3;
		vec2 cell = floor(q);
		float r = hw_drop(cell), beat = t * (1.3 + 0.6 * r) + r * 7.0;
		vec2 mid = vec2(0.3) + 0.4 * vec2(hw_drop(cell + floor(beat) * 7.0 + 3.1), hw_drop(cell + floor(beat) * 5.0 + 9.7));
		float age = fract(beat), d = length(q - cell - mid) - age * 0.3;
		sum += sin(clamp(d * 34.0, -3.1416, 3.1416)) * (1.0 - age) * (1.0 - age) * smoothstep(0.0, 0.08, age);
	}
	return sum;
}
