// What drifts in the still water over Pearlspire's grounds (Nereids/PalaceMotes.cs): specks round the camera, sinking slowly
// and carried to and fro, always the same ones in the same place of the water (each lies in a lattice of boxes, box metres a
// side, and the one box the camera is in the middle of is drawn). By day they catch the light, at night some of them glimmer.
// VERTEX: a speck's place in the box, 0 .. 1; UV: which corner; UV2.x: a phase, UV2.y: how large (metres).
shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled, skip_vertex_transform;

global uniform float hw_time;
global uniform float hw_night;
uniform float box = 26.0;
uniform float strength = 0.0;
uniform vec3 water : source_color = vec3(0.3, 0.6, 0.7);
varying float seen;
varying float glim;

void vertex() {
	float ph = UV2.x * 6.2832, t = hw_time;
	vec3 at = VERTEX * box + vec3(0.7 * sin(t * 0.11 + ph), -mod(t, 100000.0) * (0.05 + 0.08 * fract(UV2.x * 5.7)) + 0.3 * sin(t * 0.23 + ph * 3.0), 0.7 * cos(t * 0.09 + ph * 2.0));
	at = CAMERA_POSITION_WORLD + (fract((at - CAMERA_POSITION_WORLD) / box + 0.5) - 0.5) * box;
	vec3 to = at - CAMERA_POSITION_WORLD;
	float far = length(to);
	glim = hw_night * step(0.72, fract(UV2.x * 13.7)) * (0.35 + 0.65 * pow(0.5 + 0.5 * sin(t * (0.7 + fract(UV2.x * 3.3)) + ph * 5.0), 3.0));
	float size = max(UV2.y, far * 0.0011) * (1.0 + 1.2 * glim);
	seen = smoothstep(0.7, 2.0, far) * (1.0 - smoothstep(box * 0.32, box * 0.5, far)) * smoothstep(-0.2, -1.2, at.y) * min(1.0, UV2.y / (far * 0.0011));
	VERTEX = (VIEW_MATRIX * vec4(at, 1.0)).xyz + vec3((UV - 0.5) * 2.0 * size, 0.0);
}

void fragment() {
	float r = length(UV - 0.5) * 2.0, soft = clamp(1.0 - r, 0.0, 1.0);
	ALBEDO = mix(water * 1.5 + vec3(0.12), vec3(0.5, 1.0, 0.95) * 1.6, glim);
	ALPHA = strength * seen * soft * soft * (0.5 + 1.5 * glim);
}
