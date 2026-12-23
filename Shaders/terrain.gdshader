// The ground: painted vertex colours, a soft world-space variation, turf where UV.x says grass, the blue hollows of
// wind-blown drifts where UV.y says snow (the north), roads and cobbled plazas by how far off their edges are (UV2,
// Terrain.GroundLook: sharp edges with the grass hanging over them), paving where the vertex alpha says so (platforms),
// the shadows of the clouds overhead, the rain's wet and its puddles, and the same soft toon light as everything else. Ground too steep to walk on is bare rock, in
// layers: what looks like rock is what one climbs (Player/PlayerCharacter.Cliff.cs). Under water, seen by a diver,
// the light ripples over it (caustics.gdshaderinc).
shader_type spatial;
render_mode specular_disabled;

global uniform float hw_night;
global uniform float hw_time;
#include "res://Shaders/caustics.gdshaderinc"
#include "res://Shaders/shade.gdshaderinc"
#include "res://Shaders/weather.gdshaderinc"

uniform sampler2D noise_tex : hint_default_white, filter_linear_mipmap, repeat_enable;
// ProcTex.Ground: turf, gravel, cobbles, their joints
uniform sampler2D ground_tex : hint_default_white, filter_linear_mipmap_anisotropic, repeat_enable;
// Terrain.EdgeReach
const float EDGE = 6.0;
uniform float wrap = 0.3;
uniform float softness = 0.6;
// rock: where the ground's steepness (0 level .. 1 a wall: 1 - the normal's y) passes from the one to the other; its
// two colours (sRGB), layered
uniform float rock_from = 0.26;
uniform float rock_to = 0.36;
uniform vec3 rock_dark : source_color = vec3(0.37, 0.38, 0.42);
uniform vec3 rock_light : source_color = vec3(0.60, 0.58, 0.56);
// the nereids' island (WorldLayout.Palace): x, z of its middle, up to how far from it its rock is pale limestone, and how
// far beyond that it is plain again (0: there is none)
uniform vec4 pale_isle = vec4(0.0);

varying vec3 world_pos;
varying vec3 world_normal;
varying float sunny;

void vertex() {
	world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	world_normal = (MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz;
	sunny = sun_through(world_pos.xz);
}

void fragment() {
	vec3 c = srgb_to_linear(COLOR.rgb);
	float n1 = texture(noise_tex, world_pos.xz / 23.0).r;
	float n2 = texture(noise_tex, world_pos.xz / 5.0 + vec2(0.37, 0.11)).r;
	c *= 0.86 + 0.2 * n1 + 0.1 * (n2 - 0.85);
	float dist = length(VERTEX);
	float near = 1.0 - smoothstep(30.0, 85.0, dist);
	vec4 turf = texture(ground_tex, world_pos.xz / 3.4);
	// loose stones and grains on everything that is not green or white
#ifdef SURFACE_SIMPLE
	float blade = mix(0.5, turf.r, near) + (n1 - 0.85) * 1.1;
	float stones = turf.g;
#else
	// (a second reading, larger and turned: from afar no pattern repeats)
	float turf2 = texture(ground_tex, vec2(world_pos.x * 0.8 + world_pos.z * 0.6, world_pos.z * 0.8 - world_pos.x * 0.6) / 11.7).r;
	float blade = mix(0.5, turf.r, near) + (turf2 - 0.5) * 0.45;
	float stones = texture(ground_tex, world_pos.zx / 2.7).g;
#endif
	float grass = UV.x;
	if (grass > 0.01) {
		// cool at the root, warm at the tip
		vec3 m = mix(vec3(0.52, 0.7, 0.72), vec3(1.42, 1.28, 1.08), smoothstep(0.12, 0.88, blade));
#ifndef SURFACE_SIMPLE
		m *= 1.0 + 0.5 * (texture(noise_tex, world_pos.zx / 9.0 + vec2(0.63, 0.21)).r - 0.85);
#endif
		c *= mix(vec3(1.0), m, grass);
	}
	c *= mix(1.0, 0.76 + 0.48 * stones, near * (1.0 - grass) * (1.0 - UV.y));
	// snow: long drifts lying east to west, their hollows a shade bluer (the noise is 0.7..1)
	float snow = UV.y;
	if (snow > 0.01) {
		float d1 = texture(noise_tex, world_pos.xz * vec2(1.0 / 37.0, 1.0 / 15.0) + vec2(0.11, 0.53)).r;
		float d2 = texture(noise_tex, world_pos.xz * vec2(1.0 / 9.0, 1.0 / 4.0) + vec2(0.71, 0.29)).r;
		float crest = smoothstep(0.76, 0.92, d1 * 0.75 + d2 * 0.25);
		c *= mix(vec3(1.0), mix(vec3(0.74, 0.84, 0.97), vec3(1.03), crest), snow);
	}
	// rock on the steep: layers a few metres thick that dip and wobble along the face, cracks running down it
	// (half by the smooth normal, half by the triangle's own: the rock's edge follows the faces without a saw's teeth)
	vec3 face = normalize(cross(dFdx(world_pos), dFdy(world_pos)));
	float steep = 1.0 - mix(normalize(world_normal).y, abs(face.y), 0.5);
	float rock = smoothstep(rock_from, rock_to, steep + (n2 - 0.85) * 0.25);
	if (rock > 0.001) {
		float along = world_pos.x * 0.83 + world_pos.z * 0.56;
		float dip = texture(noise_tex, vec2(along / 140.0, 0.37)).r * 9.0;
		float layer = texture(noise_tex, vec2(along / 61.0, (world_pos.y + dip) / 9.5)).r;
		float fine = texture(noise_tex, vec2(along / 17.0, (world_pos.y + dip) / 2.3)).r;
		float crack = texture(noise_tex, vec2(along / 3.1, world_pos.y / 37.0)).r;
		vec3 rc = mix(rock_dark, rock_light, smoothstep(0.76, 0.93, layer * 0.7 + fine * 0.3));
		rc *= 0.88 + 0.3 * (crack - 0.7);
		float pale = pale_isle.w > 0.0 ? 1.0 - smoothstep(pale_isle.z, pale_isle.w, length(world_pos.xz - pale_isle.xy)) : 0.0;
		if (pale > 0.001) {
			// white limestone in its beds, a little green running down it from its ledges
			float run = texture(noise_tex, vec2(along / 9.0, world_pos.y / 70.0)).r * 0.65 + layer * 0.35;
			vec3 lime = mix(vec3(0.46, 0.42, 0.35), vec3(0.72, 0.68, 0.6), smoothstep(0.74, 0.93, layer * 0.7 + fine * 0.3));
			lime *= 0.92 + 0.2 * (crack - 0.7);
			rc = mix(rc, mix(lime, vec3(0.14, 0.26, 0.11), 0.35 * smoothstep(0.86, 0.93, run)), pale);
		}
		c = mix(c, rc, rock);
	}
	float bare = 0.0;	// how much of a road or a paving this is: where puddles stand
	// a dirt road: its edge wanders and the grass hangs over it, a dark lip of bare earth, two tracks worn into it and
	// something green down the middle where it is wide
	float wander = (n2 - 0.85) * 3.0;
	if (UV2.x > 0.0) {
		float d = EDGE - UV2.x + wander - 0.2;
		float fringe = d + (0.5 - blade) * 0.55 * grass;
		float aa = max(0.04, fwidth(d));
		float on = 1.0 - smoothstep(-aa, aa, fringe);
		if (on > 0.0) {
			float cover = UV.y;
			vec3 earth = mix(vec3(0.624, 0.392, 0.153), vec3(0.40, 0.368, 0.314), cover * 0.8);
			earth *= mix(1.0, 0.7 + 0.6 * stones, 0.35 + 0.65 * near) * (0.84 + 1.0 * (n1 - 0.7) * 0.6);
			earth *= mix(vec3(0.66, 0.6, 0.55), vec3(1.0), smoothstep(0.0, -0.5, fringe));
			earth *= 1.0 - 0.16 * smoothstep(0.42, 0.1, abs(d + 1.15));
			float middle = smoothstep(-1.75, -2.5, d) * smoothstep(0.8, 0.9, n2) * smoothstep(0.42, 0.62, blade) * (1.0 - cover);
			earth = mix(earth, c * 0.9, middle * 0.75);
			c = mix(c, earth, on * (1.0 - rock));
			bare = on * (1.0 - rock);
		}
	}
	// cobbles: whole stones up to the edge, moss in the joints there
	float cob = 1.0 - COLOR.a;
	float reach = UV2.y > 0.0 ? EDGE - UV2.y + wander * 0.35 : 9.0;
	if (cob > 0.01 || reach < 0.8) {
		vec4 st = texture(ground_tex, world_pos.xz / 3.0);
		float fade = 1.0 - smoothstep(45.0, 110.0, dist);
		float stone = mix(0.68, st.b, fade), joint = mix(0.06, st.a, fade);
		float aa = max(0.03, fwidth(reach));
		float on = max(cob, 1.0 - smoothstep(-aa, aa, reach - 0.3 + 0.5 * joint));
		vec3 pave = cob > 0.01 ? c : mix(vec3(0.6, 0.52, 0.4), vec3(0.58, 0.64, 0.72), UV.y * 0.55);
		pave *= stone * 1.42 * (0.9 + 0.7 * (n1 - 0.85));
		pave = mix(pave, pave * vec3(1.06, 0.98, 0.9), smoothstep(0.8, 0.92, n2));
		vec3 gap = mix(pave * vec3(0.46, 0.42, 0.4), c * 0.62, smoothstep(-2.6, -0.3, reach) * (1.0 - cob));
		pave = mix(pave, gap, joint);
		c = mix(c, pave, on);
		bare = max(bare, on);
	}
	// rain: the ground darkens, the bare earth and the stones most, and water stands in the hollows of the roads with the sky in it
	vec3 shine = vec3(0.0);
	float wet = hw_weather.x * (1.0 - snow);
	if (wet > 0.01) {
		c *= mix(vec3(1.0), mix(vec3(0.8, 0.84, 0.82), vec3(0.5, 0.47, 0.48), max(bare, rock)), wet);
		float level = smoothstep(0.9965, 0.9995, normalize(world_normal).y);
		if (bare * level > 0.01 && dist < 160.0) {
			float hollow = texture(noise_tex, world_pos.xz / 13.0 + vec2(0.19, 0.67)).r * 0.7 + n2 * 0.3 - (stones - 0.5) * 0.02;
			float fill = mix(0.73, 0.805, wet);
			float pool = bare * level * smoothstep(fill, fill - 0.007, hollow) * (1.0 - smoothstep(90.0, 160.0, dist));
			vec3 eye = normalize((INV_VIEW_MATRIX * vec4(VIEW, 0.0)).xyz);
			float ring = hw_weather.y > 0.01 && dist < 28.0 ? rain_rings(world_pos.xz * 1.6, hw_time) * (1.0 - smoothstep(16.0, 28.0, dist)) * smoothstep(0.0, 0.3, hw_weather.y) : 0.0;
			float glance = 0.07 + 0.55 * pow(1.0 - clamp(eye.y, 0.0, 1.0), 3.0);
			// (wet earth round it, darker than the rest)
			float rim = bare * level * smoothstep(fill + 0.03, fill - 0.01, hollow);
			c *= (1.0 - 0.25 * rim) * (1.0 - 0.45 * pool);
			shine = mirror_sky(vec3(-eye.x, eye.y + 0.25 + ring * 0.3, -eye.z)) * pool * max(glance + ring * 0.13, 0.0);
		}
		shine += hw_sky.rgb * wet * bare * 0.035;
	}
	c *= 1.0 + 1.6 * caustic_light(world_pos, normalize(world_normal).y, hw_time, hw_night);
	c *= sea_tint(world_pos);
	ALBEDO = c;
	EMISSION = shine;
	ROUGHNESS = 1.0;
	SPECULAR = 0.0;
}

void light() {
	float ndl = dot(NORMAL, LIGHT);
	DIFFUSE_LIGHT += LIGHT_COLOR / PI * ATTENUATION * (LIGHT_IS_DIRECTIONAL ? sunny : 1.0) * sun_light(ndl, wrap, softness, 0.3);
}
