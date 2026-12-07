// Footprints in the snow (World/Footprints.cs): a flat sole just over the ground that multiplies what is under it by a
// cold shadow, as deep as the vertex alpha says (pressed deepest in the ball and the heel) times the MultiMesh instance
// colour's alpha (a print fades as it fills in). Multiplying keeps the snow's own light: by day and by night, in sun
// and in shade, a print is that much darker than the snow round it. Sketched in tools/blender_sketch/footprints.py.
shader_type spatial;
render_mode unshaded, blend_mul, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;

/// The shadow at the bottom of a print (sRGB).
uniform vec3 shadow : source_color = vec3(0.529, 0.588, 0.706);
uniform float strength = 0.6;
/// Prints fade out from this far from the camera to that far (they are small, and the fog is not drawn on them).
uniform vec2 fade = vec2(28.0, 45.0);

varying vec3 world_pos;

void vertex() {
	world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	float far = 1.0 - smoothstep(fade.x, fade.y, distance(world_pos, CAMERA_POSITION_WORLD));
	ALBEDO = mix(vec3(1.0), shadow, clamp(COLOR.a * strength * far, 0.0, 1.0));
}
