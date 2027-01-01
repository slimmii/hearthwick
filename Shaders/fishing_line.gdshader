// A fishing line (Fishing/FishingGear.cs): one ribbon, hung by the shader between two points of the world and turned toward the camera.
// UV.y is how far along it, UV.x which side.
shader_type spatial;
render_mode unshaded, cull_disabled, world_vertex_coords;

uniform vec4 color : source_color = vec4(1.0);
instance uniform vec3 from_at = vec3(0.0);
instance uniform vec3 to_at = vec3(0.0, 0.0, 1.0);
instance uniform float sag = 0.0;

void vertex() {
	float u = UV.y;
	vec3 p = mix(from_at, to_at, u) - vec3(0.0, sag * 4.0 * u * (1.0 - u), 0.0);
	vec3 side = cross(to_at - from_at, CAMERA_POSITION_WORLD - p);
	side = dot(side, side) > 1e-8 ? normalize(side) : vec3(1.0, 0.0, 0.0);
	// (a little wider far from the eye, so it does not vanish to less than a pixel)
	VERTEX = p + side * (UV.x * 2.0 - 1.0) * max(0.006, distance(p, CAMERA_POSITION_WORLD) * 0.0011);
	NORMAL = vec3(0.0, 1.0, 0.0);
}

void fragment() { ALBEDO = color.rgb; }
