// The rock of the caves (Caves/CavesFeature.cs): the colours painted on its faces, and over them what is finer than its
// triangles: beds of stone with dark seams, a rough skin that catches the lantern (a bump worked out from its own slope across
// the screen), wet runs down the walls and puddles in the hollows of the floor that glint in every light, and frost where the
// vertex alpha says so (1 - alpha: how icy). In the light all models share (shade.gdshaderinc). The plain version
// (SURFACE_SIMPLE: Mat.Surface) has the beds and nothing else.
shader_type spatial;
render_mode specular_disabled;

#include "res://Shaders/shade.gdshaderinc"
#include "res://Shaders/weather.gdshaderinc"

uniform sampler2D noise_tex : hint_default_white, filter_linear_mipmap, repeat_enable;   // 0.7 .. 1

varying vec3 world_pos;
varying vec3 world_normal;
varying float sunny;
varying vec2 film;             // how much the wet (or the ice) on it shines, and how tightly

void vertex() {
	COLOR.rgb = srgb_to_linear(COLOR.rgb);
	world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	world_normal = (MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz;
	sunny = sun_through(world_pos.xz);
}

float grain(vec2 at) { return (texture(noise_tex, at).r - 0.7) / 0.3; }

void fragment() {
	vec3 n = normalize(world_normal);
	vec3 c = COLOR.rgb;
	float ice = 1.0 - COLOR.a, level = smoothstep(0.75, 0.95, n.y), wall = 1.0 - abs(n.y);
	float along = world_pos.x * 0.83 + world_pos.z * 0.56;
	float dip = texture(noise_tex, vec2(along / 53.0, 0.37)).r * 7.0;
	float bed = grain(vec2(along / 23.0, (world_pos.y + dip) / 5.3)), seam = grain(vec2(along / 11.0, (world_pos.y + dip) / 1.7));
	c *= mix(1.0, 0.74 + 0.36 * bed + 0.2 * seam, 0.25 + 0.75 * wall);
	film = vec2(0.0, 30.0);
#ifndef SURFACE_SIMPLE
	float dist = length(VERTEX), close = 1.0 - smoothstep(14.0, 34.0, dist);
	vec3 w = n * n; w *= w; w /= w.x + w.y + w.z;
	vec3 q = world_pos / 2.3;
	float rough = grain(q.zy) * w.x + grain(q.xz) * w.y + grain(q.xy) * w.z;
	q = world_pos / 0.61;
	float fine = grain(q.zy) * w.x + grain(q.xz) * w.y + grain(q.xy) * w.z;
	c *= mix(1.0, 0.72 + 0.34 * rough + 0.24 * fine, 0.45 + 0.55 * close);
	// wet: it runs down the walls in streaks and stands in the floor's hollows
	float run = smoothstep(0.55, 0.8, grain(vec2(along / 3.7, world_pos.y / 26.0 + 0.3)) * 0.75 + 0.25 * bed) * wall;
	float hollow = grain(world_pos.xz / 11.0 + vec2(0.3, 0.7)) * 0.75 + rough * 0.25;
	float pool = level * smoothstep(0.42, 0.37, hollow) * (1.0 - ice), damp = level * smoothstep(0.58, 0.4, hollow);
	c *= 1.0 - 0.3 * run - 0.3 * damp - 0.25 * pool;
	film = vec2(max(max(run * 0.5, 0.1 + 0.12 * damp), max(pool * 1.3, ice * 0.55)), mix(26.0, 150.0, pool));
	// the rough skin
	float h = (rough * 0.10 + fine * 0.035 + seam * 0.09 * wall) * (1.0 - pool) * (1.0 - 0.5 * ice) * close;
	vec3 px = dFdx(VERTEX), py = dFdy(VERTEX), r1 = cross(py, NORMAL), r2 = cross(NORMAL, px);
	float det = dot(px, r1);
	vec3 bent = abs(det) * NORMAL - sign(det) * (dFdx(h) * r1 + dFdy(h) * r2);
	if (dot(bent, bent) > 1e-20) NORMAL = normalize(bent);
	// frost glitters
	c += ice * smoothstep(0.93, 1.0, grain(world_pos.xz * 1.7 + world_pos.y * 1.3)) * 0.25 * close;
#endif
	float share = sky_share(n.y), f = 1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0);
	ALBEDO = c;
	EMISSION = edge_light(c, share, f, 0.12);
	AO = sky_light(share);
	ROUGHNESS = 1.0;
	SPECULAR = 0.0;
}

void light() {
	float ndl = dot(NORMAL, LIGHT), through = ATTENUATION * (LIGHT_IS_DIRECTIONAL ? sunny : 1.0);
	DIFFUSE_LIGHT += LIGHT_COLOR / PI * through * sun_light(ndl, 0.12, 0.7, 0.25);
	if (film.x > 0.0) SPECULAR_LIGHT += LIGHT_COLOR / PI * through * film.x * pow(max(dot(NORMAL, normalize(LIGHT + VIEW)), 0.0), film.y) * smoothstep(0.0, 0.2, ndl);
}
