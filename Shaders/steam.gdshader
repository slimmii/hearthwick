// Steam over the hot springs (Projects/ProjectMeshes.Springs.cs, Vapour): large soft puffs turned to the camera, each rising from the water,
// leaning with the air, growing and thinning. A vertex lies where its puff begins; UV: which corner; UV2.x a phase, UV2.y how large.
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;

global uniform float hw_time;
global uniform float hw_night;
global uniform vec4 hw_sky;
varying float life;
varying float turn;
varying float low;

void vertex() {
	life = fract(hw_time * 0.085 * (0.8 + 0.4 * fract(UV2.x * 7.7)) + UV2.x);
	turn = UV2.x * 40.0 + life * 1.6;
	vec3 at = vec3(VERTEX.x + 0.5 * sin(life * 3.0 + UV2.x * 20.0) + life * life * 0.9, VERTEX.y + 0.1 + 2.6 * life * (0.6 + 0.6 * fract(UV2.x * 5.3)), VERTEX.z + 0.4 * sin(life * 2.4 + UV2.x * 31.0));
	float size = UV2.y * (0.5 + 1.1 * life);
	vec4 mid = MODELVIEW_MATRIX * vec4(at, 1.0);
	mid.xy += (UV - 0.5) * 2.0 * size;
	VERTEX = (inverse(MODELVIEW_MATRIX) * mid).xyz;
	low = at.y + (0.5 - UV.y) * -2.0 * size;
}

void fragment() {
	vec2 q = UV - 0.5;
	q = mat2(vec2(cos(turn), sin(turn)), vec2(-sin(turn), cos(turn))) * q;
	float r = length(q * vec2(1.0, 1.0 + 0.35 * sin(turn))) * 2.0 + 0.09 * sin(atan(q.y, q.x) * 3.0 + turn * 2.0), soft = clamp(1.0 - r, 0.0, 1.0);
	soft *= soft * (3.0 - 2.0 * soft);
	ALBEDO = vec3(0.97, 0.985, 1.0) * (hw_sky.rgb * 1.02 + vec3(0.16, 0.2, 0.24) * hw_night * 0.4);
	ALPHA = 0.2 * soft * sin(3.14159 * life) * smoothstep(-0.25, 0.5, low) * mix(0.35, 1.3, smoothstep(5.0, 16.0, -VERTEX.z));   // (thin from close by: one sees who sits there)
}
