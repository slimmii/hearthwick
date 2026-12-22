// Soft toy-like shading: vertex colour x albedo (x an optional greyscale pattern texture) in the shared light
// (shade.gdshaderinc), and what the thing is made of: MeshBuilder writes a finish (Art/Finish.cs) into the vertex alpha,
// and the table below says how each shines and what grain it has close by (one read of ProcTex "detail"; without
// SURFACE_SIMPLE: Mat.Surface). An optional night glow (windows, lanterns) is driven by the global hw_night. Under water, seen by a
// diver, the light ripples over it (caustics.gdshaderinc).
shader_type spatial;
render_mode specular_disabled;

global uniform float hw_night;
global uniform float hw_time;
#include "res://Shaders/caustics.gdshaderinc"
#include "res://Shaders/shade.gdshaderinc"
#include "res://Shaders/weather.gdshaderinc"

uniform vec4 albedo : source_color = vec4(1.0);
uniform sampler2D pattern : source_color, hint_default_white, filter_linear_mipmap_anisotropic, repeat_enable;
uniform float pattern_mix = 0.0;
uniform sampler2D detail_tex : hint_default_white, filter_linear_mipmap, repeat_enable;
uniform float rim = 0.22;
uniform vec4 emission : source_color = vec4(0.0);
uniform float night_emission = 0.0;
// shining of itself in the dark of the sea (a mermaid's tail)
uniform float sea_glow = 0.0;
uniform float wrap = 0.18;
uniform float softness = 0.55;

// The finishes, in the order of Art/Finish.cs: how strong its highlight is, how tight, how much of the sky it mirrors, and
// how strong its grain is
const vec4 LOOK[14] = vec4[](
	vec4(0.10, 9.0, 0.00, 0.10),    // plain: painted, moulded
	vec4(0.09, 14.0, 0.00, 0.34),   // wood
	vec4(0.75, 26.0, 0.50, 0.10),   // metal
	vec4(0.55, 60.0, 0.22, 0.04),   // gloss: varnish, glaze, enamel
	vec4(0.00, 1.0, 0.00, 0.22),    // cloth
	vec4(0.00, 1.0, 0.00, 0.30),    // fur, wool, feathers
	vec4(0.05, 8.0, 0.00, 0.26),    // stone
	vec4(0.11, 11.0, 0.00, 0.00),   // skin
	vec4(0.34, 34.0, 0.00, 0.20),   // hair
	vec4(0.60, 44.0, 0.20, 0.08),   // wet: what comes out of the water
	vec4(0.20, 16.0, 0.03, 0.20),   // leather
	vec4(0.80, 120.0, 0.55, 0.00),  // glass
	vec4(0.05, 8.0, 0.00, 0.38),    // straw, thatch, rope
	vec4(0.16, 14.0, 0.02, 0.14));  // clay: roof tiles, pots
// ... the grain's repeats per metre (across, along), its channel in the texture (0 blotches, 1 wood, 2 weave, 3 strands),
// and how warm the edge of the light is on it (light gets a little way into skin and wool)
const vec4 GRAIN[14] = vec4[](
	vec4(0.7, 0.7, 0.0, 0.35), vec4(2.2, 0.7, 1.0, 0.4), vec4(1.5, 1.5, 0.0, 0.1), vec4(1.0, 1.0, 0.0, 0.2), vec4(6.0, 6.0, 2.0, 0.5),
	vec4(4.0, 4.0, 3.0, 0.6), vec4(1.1, 1.1, 0.0, 0.25), vec4(1.0, 1.0, 0.0, 1.0), vec4(5.0, 1.6, 3.0, 0.4), vec4(1.6, 1.6, 0.0, 0.3),
	vec4(3.0, 3.0, 0.0, 0.4), vec4(1.0, 1.0, 0.0, 0.0), vec4(3.0, 0.9, 3.0, 0.4), vec4(1.6, 1.6, 0.0, 0.4));

varying vec3 world_pos;
varying vec3 world_normal;
varying flat vec4 look;
varying flat vec4 channel;
varying flat vec2 warmth;     // x how warm the light's edge is, y 1 on metal (its shine has its own colour), 2 on hair
varying vec2 grain_uv;
varying float sunny;           // what the clouds let through of the sun
varying vec3 strand;          // the way hair falls, for the eye

void vertex() {
	int kind = clamp(int((1.0 - COLOR.a) * 31.875 + 0.5), 0, 13);
	look = LOOK[kind];
	vec4 g = GRAIN[kind];
	channel = g.z < 0.5 ? vec4(1.0, 0.0, 0.0, 0.0) : g.z < 1.5 ? vec4(0.0, 1.0, 0.0, 0.0) : g.z < 2.5 ? vec4(0.0, 0.0, 1.0, 0.0) : vec4(0.0, 0.0, 0.0, 1.0);
	warmth = vec2(g.w, kind == 2 ? 1.0 : kind == 8 ? 2.0 : 0.0);
	grain_uv = UV * g.xy;
	if (pattern_mix > 0.0) look.w = 0.0;
#ifdef SURFACE_SIMPLE
	// (only what really shines does: brass, glass, varnish, hair)
	if (look.x < 0.3) look.x = 0.0;
	if (look.z < 0.3) look.z = 0.0;
#endif
	// (to linear here and not for every pixel)
	COLOR.rgb = srgb_to_linear(COLOR.rgb);
	// a pane is the colour of what burns behind it only after dark: by day it is dark and has the sky in it
	if (kind == 11) COLOR.rgb = mix(vec3(0.05, 0.115, 0.16) * (1.0 + 0.5 * COLOR.g), COLOR.rgb, 0.08 + 0.92 * hw_night);
	world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	world_normal = (MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz;
	sunny = sun_through(world_pos.xz);
	// (roofs of thatch and tiles are dark and shine in the rain)
	if (hw_weather.x > 0.01 && kind >= 12) {
		float up = smoothstep(0.25, 0.7, normalize(world_normal).y) * hw_weather.x;
		COLOR.rgb *= 1.0 - 0.3 * up;
		look.x += up * (kind == 13 ? 0.5 : 0.15);
		look.y = mix(look.y, 40.0, up);
	}
	strand = (MODELVIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz;
}

void fragment() {
	vec3 c = albedo.rgb * COLOR.rgb;
	if (pattern_mix > 0.0) c *= mix(vec3(1.0), texture(pattern, UV).rgb, pattern_mix);
#ifndef SURFACE_SIMPLE
	else if (look.w > 0.0) c *= 1.0 + (dot(texture(detail_tex, grain_uv), channel) - 0.5) * 2.0 * look.w;
#endif
	float share = sky_share(normalize(world_normal).y);
	c *= 1.0 + 1.3 * caustic_light(world_pos, share * 2.0 - 1.0, hw_time, hw_night);
	c *= sea_tint(world_pos);
	float f = 1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0);
	vec3 e = emission.rgb + edge_light(c, share, f, rim) + c * night_emission * max(hw_night, sea_dark(world_pos, 0.0));
	if (sea_glow > 0.0) e += c * sea_glow * sea_dark(world_pos, hw_night) * (0.55 + 0.9 * f);
	if (look.z > 0.0) {
		vec3 r = (INV_VIEW_MATRIX * vec4(reflect(-VIEW, NORMAL), 0.0)).xyz;
		vec3 m = mirror_sky(r);
		// metal takes the sky on in its own colour, all over; paint and glass only show it, most at their edges
		e += warmth.y == 1.0 ? m * c * look.z * 1.6 : m * look.z * (0.18 + 0.82 * f * f);
		if (warmth.y == 1.0) c *= 0.72;
	}
	ALBEDO = c;
	ROUGHNESS = 1.0;
	SPECULAR = 0.0;
	AO = sky_light(share);
	EMISSION = e;
}

void light() {
	float ndl = dot(NORMAL, LIGHT);
	float through = ATTENUATION * (LIGHT_IS_DIRECTIONAL ? sunny : 1.0);
	DIFFUSE_LIGHT += LIGHT_COLOR / PI * through * sun_light(ndl, wrap, softness, warmth.x);
	if (look.x > 0.0) {
		vec3 h = normalize(LIGHT + VIEW);
		float s;
		if (warmth.y == 2.0) {
			// hair shines in a ring across its strands
			float t = dot(normalize(strand - NORMAL * dot(strand, NORMAL) + vec3(0.0001)), h);
			s = pow(sqrt(max(1.0 - t * t, 0.0)), look.y);
		} else {
			s = pow(max(dot(NORMAL, h), 0.0), look.y);
		}
		s *= look.x * smoothstep(0.0, 0.25, ndl);
		SPECULAR_LIGHT += LIGHT_COLOR / PI * through * s * (warmth.y == 1.0 ? ALBEDO * 2.2 : mix(vec3(1.0), ALBEDO, 0.35));
	}
}
