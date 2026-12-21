// The ground: painted vertex colours, a soft world-space variation, stamped grass marks where UV.x says grass, the blue
// hollows of wind-blown drifts where UV.y says snow (the north), cobbles where the vertex alpha says so (plaza),
// drifting cloud shadows, and the same soft toon light as everything else. Ground too steep to walk on is bare rock, in
// layers: what looks like rock is what one climbs (Player/PlayerCharacter.Cliff.cs). Under water, seen by a diver,
// the light ripples over it (caustics.gdshaderinc).
shader_type spatial;
render_mode specular_disabled;

global uniform float hw_night;
global uniform float hw_time;
#include "res://Shaders/caustics.gdshaderinc"

uniform sampler2D noise_tex : hint_default_white, filter_linear_mipmap, repeat_enable;
uniform sampler2D cobble_tex : hint_default_white, filter_linear_mipmap_anisotropic, repeat_enable;
// grass marks around 0.9 (darker blades, paler dots): ProcTex "grass"
uniform sampler2D grass_tex : hint_default_white, filter_linear_mipmap_anisotropic, repeat_enable;
uniform float grass_marks = 1.0;
uniform float cloud_shadow = 0.1;
uniform float wrap = 0.3;
uniform float softness = 0.6;
// rock: where the ground's steepness (0 level .. 1 a wall: 1 - the normal's y) passes from the one to the other; its
// two colours (sRGB), layered
uniform float rock_from = 0.26;
uniform float rock_to = 0.36;
uniform vec3 rock_dark : source_color = vec3(0.37, 0.38, 0.42);
uniform vec3 rock_light : source_color = vec3(0.60, 0.58, 0.56);
// the nagas' island (WorldLayout.Naga): x, z of its middle, up to how far from it its rock is black and overgrown, and how
// far beyond that it is plain again (0: there is none)
uniform vec4 drowned = vec4(0.0);

varying vec3 world_pos;
varying vec3 world_normal;

void vertex() {
	world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	world_normal = (MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz;
}

vec3 srgb_to_linear(vec3 c) {
	return mix(c / 12.92, pow((c + vec3(0.055)) / 1.055, vec3(2.4)), step(vec3(0.04045), c));
}

void fragment() {
	vec3 c = srgb_to_linear(COLOR.rgb);
	float n1 = texture(noise_tex, world_pos.xz / 23.0).r;
	float n2 = texture(noise_tex, world_pos.xz / 5.0 + vec2(0.37, 0.11)).r;
	c *= 0.86 + 0.2 * n1 + 0.1 * (n2 - 0.85);
	// grass: the stamped marks near the camera, and a broader mottling that carries further
	float grass = UV.x * grass_marks;
	if (grass > 0.01) {
		float dist = length(VERTEX);
		float fine = texture(grass_tex, world_pos.xz / 4.0).r / 0.9;
		float m = mix(1.0, fine, 1.0 - smoothstep(35.0, 80.0, dist));
		m *= 1.0 + 0.3 * (texture(noise_tex, world_pos.zx / 9.0 + vec2(0.63, 0.21)).r - 0.85);
		c *= mix(1.0, m, grass);
	}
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
		float black = drowned.w > 0.0 ? 1.0 - smoothstep(drowned.z, drowned.w, length(world_pos.xz - drowned.xy)) : 0.0;
		if (black > 0.001) {
			// moss running down it from its ledges
			float run = texture(noise_tex, vec2(along / 9.0, world_pos.y / 70.0)).r * 0.65 + layer * 0.35;
			vec3 moss = mix(vec3(0.045, 0.1, 0.03), vec3(0.09, 0.16, 0.035), smoothstep(0.75, 0.95, fine));
			rc = mix(rc, mix(rc * vec3(0.22, 0.3, 0.31), moss, 0.8 * smoothstep(0.86, 0.93, run)), black);
		}
		c = mix(c, rc, rock);
	}
	float cob = 1.0 - COLOR.a;
	if (cob > 0.01) {
		float p = texture(cobble_tex, world_pos.xz / 2.6).r;
		c = mix(c, c * p * 1.08, cob);
	}
	// cloud shadows drifting east (none at night)
	float cl = texture(noise_tex, world_pos.xz / 310.0 + vec2(hw_time * 0.004, hw_time * 0.0015)).r;
	c *= 1.0 - cloud_shadow * (1.0 - hw_night) * smoothstep(0.78, 0.9, cl) * 1.0;
	c *= 1.0 + 1.6 * caustic_light(world_pos, normalize(world_normal).y, hw_time, hw_night);
	c *= sea_tint(world_pos);
	ALBEDO = c;
	ROUGHNESS = 1.0;
	SPECULAR = 0.0;
}

void light() {
	float ndl = dot(NORMAL, LIGHT);
	float lit = smoothstep(-wrap, -wrap + softness, ndl);
	DIFFUSE_LIGHT += LIGHT_COLOR / PI * ATTENUATION * lit;
}
