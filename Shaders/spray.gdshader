// The spray where a cascade falls into the sea (Nereids/PalaceCascades.cs), or a brook's into its pool (World/BrooksFeature.cs): soft puffs turned to the camera, each going out from
// the middle and up as it grows and thins, again and again; and under the surface (deep > 0) the cloud of bubbles it drives
// down, rising. A vertex lies where its puff is headed; UV: which corner; UV2.x: a phase, UV2.y: how large.
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;

global uniform float hw_time;
global uniform float hw_night;
global uniform vec4 hw_sky;
uniform float rise = 6.0;
uniform float rate = 0.3;
uniform float dense = 0.34;
uniform float deep = 0.0;
varying float life;
varying float high;

void vertex() {
	life = fract(hw_time * rate * (0.8 + 0.4 * fract(UV2.x * 7.7)) + UV2.x);
	vec3 at = deep > 0.0 ? vec3(VERTEX.x * (1.0 - 0.35 * life), -deep * (1.0 - life) * (0.5 + 0.5 * fract(UV2.x * 3.1)), VERTEX.z * (1.0 - 0.35 * life))
		: vec3(VERTEX.x * (0.35 + 0.9 * life), rise * life * (2.0 - life) * (0.45 + 0.55 * fract(UV2.x * 5.3)), VERTEX.z * (0.35 + 0.9 * life));
	float size = UV2.y * (0.45 + 0.9 * life);
	vec4 mid = MODELVIEW_MATRIX * vec4(at, 1.0);
	mid.xy += (UV - 0.5) * 2.0 * size;
	VERTEX = (inverse(MODELVIEW_MATRIX) * mid).xyz;
	high = at.y + (0.5 - UV.y) * -2.0 * size;
}

void fragment() {
	float r = length(UV - 0.5) * 2.0, soft = clamp(1.0 - r, 0.0, 1.0);
	soft *= soft * (3.0 - 2.0 * soft);
	vec3 light = hw_sky.rgb * 1.05 + vec3(0.16, 0.24, 0.27) * hw_night * 0.4;
	ALBEDO = (deep > 0.0 ? vec3(0.55, 0.85, 0.9) : vec3(0.95, 0.985, 1.0)) * light;
	// (it lies on the water rather than being cut off by it)
	ALPHA = dense * soft * sin(3.14159 * life) * (deep > 0.0 ? 1.0 : smoothstep(-0.2, 2.2, high));
}
