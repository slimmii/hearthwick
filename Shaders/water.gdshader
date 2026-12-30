// Stylised water: a teal body that gets deeper and less transparent away from the shore, a soft foam line where it
// meets the ground (scene depth), moving ripples and a few sparkles in the sun. From under the water (a diver,
// Diving/DivingFeature.cs) the surface shows the sky's light straight overhead, wobbling with the waves, and further
// off a dim silvery mirror.
//
// Waves (World/Waves.cs bakes where and how big, wave_tex, and rides boats and swimmers on the same trains: keep WAVE in
// step with Waves.Trains): a swell rolls in from the south, lit in bands on its faces, its crests lighter and breaking
// white out at sea; in the shallows it gives way to lines of surf running up the beach along the depth's contours. A
// lake only chops a little. The rivers flow (Terrain.BuildWater gives their vertices the current in UV and a red of 0
// in COLOR): their ripples and streaks of foam are carried down the stream, and where a green below 1 says that it runs steep
// or under a fall the water is white; a blue below 1 is the ice along its banks in the snowy north.
//
// Two waters in one file: with WATER_SIMPLE defined (World/Terrain.cs DetailedWater, the graphics settings) it reads
// neither the screen nor the depth, which spares the engine a copy of both every frame. How deep it is then comes from the
// ground's heights, and what lies under it shows through by blending; only the ground makes foam (no rings round posts,
// reeds or swimmers), and nothing under water shimmers.
shader_type spatial;
render_mode specular_disabled, cull_disabled, depth_draw_always;

global uniform float hw_night;
#include "res://Shaders/weather.gdshaderinc"
// seconds on the clock the waves run by (Terrain.WaveClock: game time, so slow motion slows them; Waves.At reads the same)
global uniform float hw_waves;
// the rowboats nearest the camera (Boats/BoatsFeature.cs): x, z, yaw, 1 when there is one. Their hulls' floors lie under
// the waterline, so the water is cut away inside them.
// where the queens' cascades fall into the sea (Nereids/PalaceCascades.cs): x and z of the one, x and z of the other
global uniform vec4 hw_pour;
global uniform vec4 hw_boat0;
global uniform vec4 hw_boat1;
global uniform vec4 hw_boat2;
global uniform vec4 hw_boat3;
// the inside of the hull a little under the waterline, its half width from the bow (t = -1) to the stern (t = 1) in
// steps of 1/8 (Boats/BoatMeshes.cs InnerHalf; Boats/Model/Rowing.cs HalfLen)
const float HULL[17] = float[](0.0, 0.042, 0.188, 0.290, 0.370, 0.424, 0.463, 0.486, 0.494, 0.490, 0.477, 0.454, 0.421, 0.380, 0.325, 0.258, 0.184);

// the swell's trains (Waves.Trains): direction x, z, wave number, angular speed; then height, steepness, phase
const vec4 WAVE[4] = vec4[](
	vec4(0.11915, -0.99288, 0.24166, 1.15478),
	vec4(-0.35522, -0.93478, 0.41888, 1.52034),
	vec4(0.48192, -0.87622, 0.69813, 1.96275),
	vec4(-0.14834, -0.98894, 1.14240, 2.51076));
const vec3 WAVE_B[4] = vec3[](vec3(0.22, 0.55, 0.0), vec3(0.11, 0.5, 1.7), vec3(0.05, 0.45, 4.1), vec3(0.025, 0.4, 2.3));
const float WAVE_TOP = 0.405; // the sum of the heights
// each train flattened between these distances from the camera, where the sheet's vertices (Terrain.SheetMesh) grow
// too far apart to carry it and it would break up into a moire
const vec2 WAVE_FADE[4] = vec2[](vec2(270.0, 467.0), vec2(146.0, 244.0), vec2(86.0, 139.0), vec2(52.0, 83.0));
const float DEPTH_SCALE = 6.0; // Waves.DepthScale

bool in_boat(vec4 b, vec2 p) {
	if (b.w < 0.5) return false;
	vec2 d = p - b.xy;
	float c = cos(b.z), s = sin(b.z);
	float lx = d.x * c - d.y * s, lz = d.x * s + d.y * c;
	float t = lz / 1.5;
	if (t <= -1.0 || t >= 0.97) return false;
	float f = (t + 1.0) * 8.0;
	int i = int(floor(f));
	return abs(lx) < mix(HULL[i], HULL[min(i + 1, 16)], fract(f));
}

#ifdef WATER_SIMPLE
// the ground's height at each heightfield sample, less ground_map.w
uniform sampler2D ground_tex : filter_linear, repeat_disable;
// the first sample's world x and z, the spacing of the samples, the height the texture's values are measured from
uniform vec4 ground_map = vec4(0.0, 0.0, 2.0, 0.0);
#else
uniform sampler2D depth_tex : hint_depth_texture, filter_linear, repeat_disable;
uniform sampler2D screen_tex : hint_screen_texture, filter_linear_mipmap, repeat_disable;
#endif
uniform sampler2D noise_tex : hint_default_white, filter_linear_mipmap, repeat_enable;
// Waves.Build: r how big the waves are, g the depth / DEPTH_SCALE, b how much it is the sea; over x in [-1024, 1024] and z
// from -1024 to the world's south edge (bake_map: the first sample's x and z, the spacing)
uniform sampler2D wave_tex : hint_default_black, filter_linear, repeat_disable;
uniform vec3 bake_map = vec3(-1024.0, -1024.0, 2.0);
uniform vec3 shallow : source_color = vec3(0.45, 0.85, 0.86);
// the water's own colour as a diver sees it now (DayNight.WaterColor)
uniform vec3 under : source_color = vec3(0.13, 0.45, 0.52);
uniform vec3 deep : source_color = vec3(0.13, 0.47, 0.66);
uniform vec2 flow = vec2(0.0, 0.0);
// the sheet follows the camera (Terrain): its vertices are kept inside the water's square
uniform vec4 sheet_rect = vec4(-1e6, -1e6, 1e6, 1e6);

varying vec3 world_pos;
varying vec4 wave_info; // the bake's r, g, b; the swell's height here over its tallest (-1 .. 1)
varying vec2 current;   // a river's current (m/s), 0 elsewhere
varying float river;
varying float white;     // how white a river runs here
varying float icy;       // the ice along a river's banks: from 0.3 on it lies there
varying float sunny;

vec4 wave_bake(vec2 p) {
	vec2 uv = ((p - bake_map.xy) / bake_map.z + 0.5) / vec2(textureSize(wave_tex, 0));
	return texture(wave_tex, uv);
}

void vertex() {
	world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	sunny = sun_through(world_pos.xz);
	river = COLOR.r < 0.5 ? 1.0 : 0.0;
	white = river * (1.0 - COLOR.g);
	icy = river * (1.0 - COLOR.b);
	current = river > 0.5 ? UV : flow;
	if (river < 0.5) {
		vec2 p = clamp(world_pos.xz, sheet_rect.xy, sheet_rect.zw);
		vec4 bake = wave_bake(p);
		float size = bake.r;
		float cam = length(p - CAMERA_POSITION_WORLD.xz);
		vec3 off = vec3(0.0);
		vec3 n = vec3(0.0, 1.0, 0.0);
		float hsum = 0.0;
		for (int i = 0; i < 4; i++) {
			vec4 w = WAVE[i];
			vec3 b = WAVE_B[i];
			float period = 6.2831853 / w.w;
			float ph = w.z * dot(w.xy, p) - w.w * mod(hw_waves, period) + b.z;
			float s = sin(ph), c = cos(ph);
			float f = size * (1.0 - smoothstep(WAVE_FADE[i].x, WAVE_FADE[i].y, cam));
			float a = b.x * f;
			float q = b.y / (w.z * 4.0);
			off += vec3(w.x * q * f * c, a * s, w.y * q * f * c);
			hsum += b.x * s * (1.0 - smoothstep(WAVE_FADE[i].x, WAVE_FADE[i].y, cam));
			n.x -= w.x * w.z * a * c;
			n.z -= w.y * w.z * a * c;
			n.y -= b.y * 0.25 * f * s;
		}
		wave_info = vec4(bake.rgb, hsum / WAVE_TOP);
		vec3 at = vec3(p.x + off.x, world_pos.y + off.y, p.y + off.z);
		world_pos = at;
		VERTEX = (inverse(MODEL_MATRIX) * vec4(at, 1.0)).xyz;
		NORMAL = normalize((inverse(MODEL_MATRIX) * vec4(normalize(n), 0.0)).xyz);
	} else {
		wave_info = vec4(0.0, 0.0, 0.0, 0.0);
		float bob = sin(world_pos.x * 0.35 + TIME * 1.3) * 0.015 + cos(world_pos.z * 0.29 + TIME * 1.1) * 0.015;
		VERTEX.y += bob;
		world_pos.y += bob;
	}
}

#ifdef WATER_SIMPLE
// how deep the water is under this point (past the heightfield's edge: deep sea)
float depth_here() {
	vec2 uv = ((world_pos.xz - ground_map.xy) / ground_map.z + 0.5) / vec2(textureSize(ground_tex, 0));
	if (uv.x < 0.0 || uv.y < 0.0 || uv.x > 1.0 || uv.y > 1.0) return 30.0;
	return world_pos.y - (texture(ground_tex, uv).r + ground_map.w);
}
#endif

// ripples carried by a current: two copies of the noise slide down it half a cycle apart and take turns, so it never
// stretches; along the current the noise is drawn out into streaks
float carried(vec2 p, vec2 cur, float t, out float streak) {
	float speed = length(cur);
	vec2 dir = speed > 0.01 ? cur / speed : vec2(1.0, 0.0);
	vec2 side = vec2(-dir.y, dir.x);
	vec2 q = vec2(dot(p, dir), dot(p, side));
	float cyc = 2.0;
	float f0 = fract(t / cyc), f1 = fract(t / cyc + 0.5);
	float w0 = 1.0 - abs(f0 * 2.0 - 1.0);
	vec2 m0 = vec2(speed * f0 * cyc, 0.0), m1 = vec2(speed * f1 * cyc, 0.0);
	vec2 o0 = vec2(0.37, 0.11), o1 = vec2(0.71, 0.53);
	float n0 = texture(noise_tex, (q - m0) / vec2(7.0, 2.2) + o0).r * 0.6 + texture(noise_tex, (q - m0) / vec2(3.5, 1.4) + o0.yx).r * 0.4;
	float n1 = texture(noise_tex, (q - m1) / vec2(7.0, 2.2) + o1).r * 0.6 + texture(noise_tex, (q - m1) / vec2(3.5, 1.4) + o1.yx).r * 0.4;
	float s0 = texture(noise_tex, (q - m0) / vec2(14.0, 0.9) + o1).r;
	float s1 = texture(noise_tex, (q - m1) / vec2(14.0, 0.9) + o0).r;
	streak = mix(s1, s0, w0);
	return mix(n1, n0, w0);
}

void fragment() {
	if (in_boat(hw_boat0, world_pos.xz) || in_boat(hw_boat1, world_pos.xz) || in_boat(hw_boat2, world_pos.xz) || in_boat(hw_boat3, world_pos.xz)) discard;
#ifdef WATER_SIMPLE
	// how far the eye looks through the water to the ground: the depth, longer the more slanting the look
	float depth = depth_here();
	// (over dry ground nothing shows through from afar, where the ground is drawn coarser and can dip under the water)
	if (depth < -0.05) discard;
	vec3 to_eye = normalize(INV_VIEW_MATRIX[3].xyz - world_pos);
	float thickness = max(depth, 0.0) / max(abs(to_eye.y), 0.03);
#else
	float depth = texture(depth_tex, SCREEN_UV).r;
	vec4 ndc = vec4(SCREEN_UV * 2.0 - 1.0, depth, 1.0);
	vec4 view = INV_PROJECTION_MATRIX * ndc;
	view.xyz /= view.w;
	float scene_dist = -view.z;
	float water_dist = -VERTEX.z;
	float thickness = max(scene_dist - water_dist, 0.0);
#endif

	float t = hw_waves;
	float size = wave_info.r, sea = wave_info.b, crest = wave_info.a;
	float water_depth = wave_info.g * DEPTH_SCALE;
	// the small ripples drift in with the swell
	vec2 drift = vec2(0.0, -0.35) * size;
	vec2 uv1 = world_pos.xz / 9.0 + vec2(t * 0.02, t * 0.013) - drift * t / 9.0 + flow * t;
	vec2 uv2 = world_pos.xz / 5.0 - vec2(t * 0.017, -t * 0.021) - drift * t / 5.0 + flow * t * 1.3;
	float n = texture(noise_tex, uv1).r * 0.6 + texture(noise_tex, uv2).r * 0.4;
	float streak = 0.0;
	float speed = length(current);
	if (speed > 0.05) n = mix(n, carried(world_pos.xz, current, t, streak), smoothstep(0.05, 0.4, speed));
	float rip = smoothstep(0.88, 0.95, n);
	// (the noise texture lies between 0.7 and 1: this is it over 0 .. 1)
	float nn = clamp((n - 0.7) / 0.3, 0.0, 1.0);

	if (!FRONT_FACING) {
		// from under the water: how straight up one looks at this bit of the surface (VIEW runs from it to the camera)
		vec3 to_cam = normalize((INV_VIEW_MATRIX * vec4(VIEW, 0.0)).xyz);
		float overhead = smoothstep(0.55, 0.85, -to_cam.y);
		// (the colour of the water round it, so the surface runs out into it)
		vec3 mirror = under * (0.82 + 0.2 * n);
		ALBEDO = vec3(0.0);
		ROUGHNESS = 1.0;
#ifdef WATER_SIMPLE
		// (the sky itself shows through; what is added to it is divided by the alpha it will be blended with)
		ALPHA = 1.0 - overhead * 0.9;
		EMISSION = (mirror * (1.0 - overhead) + (shallow * 0.2 + vec3(0.35) * rip) * overhead) / ALPHA;
#else
		vec3 sky = texture(screen_tex, SCREEN_UV + (n - 0.85) * 0.04 + NORMAL.xy * 0.03).rgb;
		EMISSION = mix(mirror, sky * 1.15 + shallow * 0.2, overhead) + vec3(0.35) * rip * overhead;
		ALPHA = 1.0;
#endif
	} else {
		float d = clamp(thickness / 2.2, 0.0, 1.0);
		vec3 col = mix(shallow, deep, d);
		// the swell: its crests a little lighter and greener, its troughs a little deeper
		col = mix(col, shallow * 1.08, clamp(crest, 0.0, 1.0) * 0.35 * size);
		col = mix(col, deep * 0.88, clamp(-crest, 0.0, 1.0) * 0.3 * size);
		// ripples: soft bright bands
		col += vec3(0.12) * rip;
		// out at sea the tallest crests break white here and there
		float cap = smoothstep(0.55, 0.85, crest) * smoothstep(0.55, 0.8, nn) * size * sea;
		// a river's streaks of foam, carried down it
		float fleck = smoothstep(0.62, 0.8, clamp((streak - 0.7) / 0.3, 0.0, 1.0)) * smoothstep(0.3, 1.2, speed) * (0.5 + 0.5 * smoothstep(0.4, 0.7, nn));
		// surf: lines of foam running in up the beach, thinning as they go, gentler on a lake. How far out a point is
		// is its depth over the bottom's slope (from the bake), so on any beach they come in SURF_GAP apart at SURF_SPEED
		float surf = 0.0;
		if (water_depth > 0.0 && water_depth < 2.4) {
			vec2 e = vec2(2.0, 0.0);
			float gx = wave_bake(world_pos.xz + e.xy).g - wave_bake(world_pos.xz - e.xy).g;
			float gz = wave_bake(world_pos.xz + e.yx).g - wave_bake(world_pos.xz - e.yx).g;
			float slope = max(length(vec2(gx, gz)) * DEPTH_SCALE / 4.0, 0.012);
			float out_m = water_depth / slope;
			float ph = out_m / 9.0 + t * (1.5 / 9.0) + (nn - 0.5) * 0.25 + crest * 0.05;
			float line = fract(ph);
			float band = smoothstep(0.84, 0.9, line) * (1.0 - smoothstep(0.93, 0.99, line));
			float wash = smoothstep(0.3, 1.5, out_m) * (1.0 - smoothstep(18.0, 34.0, out_m)) * (1.0 - smoothstep(1.4, 2.4, water_depth));
			surf = band * wash * mix(0.3, 0.9, sea) * smoothstep(0.25, 0.55, nn);
		}
		// foam along the shore
		float foam = 1.0 - smoothstep(0.0, 0.35 + n * 0.25 + 0.25 * sea * size, thickness);
		foam = max(foam, max(cap * 0.8, max(surf, fleck * 0.5)));
		// white water: strands of foam that close up the rougher it runs
		if (white > 0.01) {
			float strands = clamp((streak - 0.7) / 0.3, 0.0, 1.0) * 0.6 + nn * 0.4;
			foam = max(foam, smoothstep(0.85 - 0.8 * white, 1.05 - 0.55 * white, strands) * smoothstep(0.0, 0.15, white));
		}
		// under a queen's cascade it boils white, and rings run out from it
		float pour = min(distance(world_pos.xz, hw_pour.xy), distance(world_pos.xz, hw_pour.zw));
		if (pour < 34.0) {
			float boil = 1.0 - smoothstep(4.5, 11.0, pour + (0.5 - nn) * 6.0);
			float ring = smoothstep(0.35, 0.95, sin(pour * 1.15 - hw_waves * 3.2 + nn * 2.6)) * (1.0 - smoothstep(9.0, 34.0, pour)) * (0.4 + 0.6 * nn);
			foam = max(foam, max(boil, ring * 0.6));
		}
		col = mix(col, vec3(0.97, 0.99, 1.0), foam * 0.85);

		// the sky's sheen on the faces turned away from the eye, so the swell shows when looked across
		float fres = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 5.0);
		float closed = smoothstep(0.6, 0.95, hw_weather.w);
		col = mix(col, vec3(0.78, 0.92, 0.98) * mix(1.0, 0.25, hw_night) * (1.0 - 0.3 * closed), fres * 0.22 * (1.0 - foam));
		// rain: rings everywhere, close by; farther off the water is only rough with it
		if (hw_weather.y > 0.01) {
			float away = -VERTEX.z, hard = smoothstep(0.0, 0.4, hw_weather.y);
			if (away < 45.0) col += vec3(0.19) * rain_rings(world_pos.xz, hw_waves) * hard * (1.0 - smoothstep(20.0, 45.0, away));
		}
		// under a closed sky the water is as grey as what it mirrors
		col = mix(col, dot(col, vec3(0.3, 0.6, 0.1)) * vec3(0.94, 1.02, 1.06), 0.42 * closed * (1.0 - foam));

		// ice along the banks: its edge winds and has a bright rim, snow lies on most of it, the thinner toward the water
		float ice = 0.0;
		if (icy > 0.02) {
			float wind = texture(noise_tex, world_pos.xz / 6.0).r * 0.6 + texture(noise_tex, world_pos.xz / 2.3 + 0.4).r * 0.4;
			wind = clamp((wind - 0.7) / 0.3, 0.0, 1.0);
			float in_ice = icy - 0.3 + (wind - 0.5) * 0.28;
			ice = smoothstep(0.0, 0.02, in_ice);
			vec3 sheet = mix(vec3(0.60, 0.79, 0.88), vec3(0.93, 0.965, 0.99), smoothstep(0.03, 0.3, in_ice + (wind - 0.5) * 0.2));
			sheet = mix(vec3(0.95, 0.985, 1.0), sheet, smoothstep(0.02, 0.05, in_ice));
			// (the lane of open water between it is dark)
			col = mix(mix(col, deep * 0.8, 0.55 * (1.0 - foam) * smoothstep(0.02, 0.12, icy)), sheet, ice);
		}

		// see the ground through shallow water
		float clarity = (1.0 - d) * 0.55 * (1.0 - foam) * (1.0 - ice) * (1.0 - 0.6 * smoothstep(0.02, 0.12, icy));
#ifdef WATER_SIMPLE
		ALBEDO = col;
		ALPHA = 1.0 - clarity;
#else
		vec3 behind = texture(screen_tex, SCREEN_UV + (n - 0.85) * 0.01 + NORMAL.xy * 0.01).rgb;
		ALBEDO = mix(col, behind, clarity);
		ALPHA = 1.0;
#endif
		ROUGHNESS = 1.0;
		float sparkle = smoothstep(0.955, 0.985, n) * (1.0 - ice) * (1.0 - hw_night) * (1.0 - foam) * (1.0 - 0.8 * closed) * sunny;
		EMISSION = vec3(0.6) * sparkle + ALBEDO * 0.05;
		NORMAL = normalize(NORMAL + vec3((n - 0.85) * 0.15, 0.0, 0.0));
	}
}

void light() {
	float ndl = dot(NORMAL, LIGHT);
	DIFFUSE_LIGHT += LIGHT_COLOR / PI * ATTENUATION * (LIGHT_IS_DIRECTIONAL ? sunny : 1.0) * smoothstep(-0.3, 0.4, ndl);
}
