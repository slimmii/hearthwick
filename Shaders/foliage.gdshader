// The toon look (Shaders/toon.gdshader: vertex colour, a wide soft light band, a faint rim) plus a gentle wind sway for
// plants: vertices bend with their height above sway_start (quadratically, so stems stay rooted), in world space so a
// whole meadow leans the same way, with slow gusts. The phase comes from the instance's world position (MultiMeshes).
shader_type spatial;
// (leaves are single faces, seen from both sides)
render_mode specular_disabled, cull_disabled;

#include "res://Shaders/shade.gdshaderinc"
#include "res://Shaders/weather.gdshaderinc"
global uniform float hw_night;
// bodies passing through (World/FoliagePush.cs): xyz = the feet in world space, w = the radius (0: unused)
global uniform vec4 hw_push0;
global uniform vec4 hw_push1;
global uniform vec4 hw_push2;
global uniform vec4 hw_push3;

uniform vec4 albedo : source_color = vec4(1.0);
uniform float rim = 0.22;
uniform float wrap = 0.18;
uniform float softness = 0.5;
uniform float night_emission = 0.0;
// wind: a vertex sway_height metres above sway_start moves about `sway` metres
uniform float sway = 0.08;
uniform float sway_start = 0.0;
uniform float sway_height = 1.0;
uniform float sway_speed = 1.6;
// parting: how far (metres) the leaves move aside for a body, 0 = not at all; push_height = the plant's height
// (the base stays rooted, the top moves most)
uniform float push = 0.0;
uniform float push_height = 0.8;
// a bush of clumps: each leans aside as one piece (its centre is in UV), where thin plants bend vertex by vertex
uniform bool push_clumps = false;

varying vec3 world_normal;
varying float sunny;

// How a body at p (w: radius) moves a vertex at world position wp, y above the plant's foot: away from it and a
// little down, most at its centre, nothing at its radius or far above / below it (thin plants: grass blades).
vec3 part(vec4 p, vec3 wp, float y) {
	if (p.w <= 0.0) return vec3(0.0);
	vec2 d = wp.xz - p.xz;
	float dist = length(d);
	if (dist >= p.w) return vec3(0.0);
	float f = 1.0 - dist / p.w;
	f = f * f * (3.0 - 2.0 * f);
	f *= 1.0 - smoothstep(1.2, 2.0, abs(wp.y - (p.y + 0.7)));
	float root = clamp(y / push_height, 0.0, 1.0);
	vec2 dir = dist > 0.001 ? d / dist : vec2(1.0, 0.0);
	float move = min(push * f * root, p.w - dist);
	return vec3(dir.x * move, -0.3 * push * f * root, dir.y * move);
}

// The same for a bush made of clumps (push_clumps): a whole clump (centre cw in world space, outward: the way it
// hangs out from the bush's stem) leans away as one piece, like a branch pushed aside, and dips a little. xyz: the
// lean per unit of height (xz) and the dip (y).
vec3 lean(vec4 p, vec3 cw, vec2 outward) {
	if (p.w <= 0.0) return vec3(0.0);
	vec2 d = cw.xz - p.xz;
	float dist = length(d);
	float reach = p.w + 0.25;
	if (dist >= reach) return vec3(0.0);
	float f = 1.0 - dist / reach;
	f = f * f * (3.0 - 2.0 * f);
	f *= 1.0 - smoothstep(1.2, 2.0, abs(cw.y - (p.y + 0.5)));
	vec2 dir = normalize(d + outward * 0.35 + vec2(0.0001, 0.0));
	return vec3(dir.x * f, f, dir.y * f);
}

void vertex() {
	// MultiMeshes with custom data (alpha 1) tint the parts built with a vertex alpha below 0.75 by INSTANCE_CUSTOM.rgb
	// (Instancer.cs, Foliage.Tint); everything else keeps its colour.
	if (COLOR.a < 0.75 && INSTANCE_CUSTOM.a > 0.5) COLOR.rgb *= INSTANCE_CUSTOM.rgb;
	// (to linear here and not for every pixel)
	COLOR = vec4(srgb_to_linear(COLOR.rgb), 1.0);
	world_normal = (MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz;
	vec3 origin = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz;
	sunny = sun_through(origin.xz);
	float h = max(VERTEX.y - sway_start, 0.0) / sway_height;
	float k = h * h * sway;
	float t = TIME * sway_speed + origin.x * 0.21 + origin.z * 0.17;
	float gust = 0.55 + 0.45 * sin(TIME * 0.31 + origin.x * 0.011 + origin.z * 0.013);
	vec2 off = vec2(sin(t) + 0.35 * sin(t * 2.3 + 1.7) + 0.6, cos(t * 0.8 + 0.6) * 0.5 + 0.3) * k * gust;
	// the offset is in world space: bring it into the instance's local space
	vec3 woff = vec3(off.x, 0.0, off.y);
	if (push > 0.0 && push_clumps) {
		// UV: the clump's centre (local x, z)
		vec3 cl = vec3(UV.x, 0.3, UV.y);
		vec3 cw = (MODEL_MATRIX * vec4(cl, 1.0)).xyz;
		vec2 outw = (MODEL_MATRIX * vec4(UV.x, 0.0, UV.y, 0.0)).xz;
		vec3 l = lean(hw_push0, cw, outw) + lean(hw_push1, cw, outw) + lean(hw_push2, cw, outw) + lean(hw_push3, cw, outw);
		float amt = min(l.y, 1.0);
		float root = clamp(VERTEX.y / push_height, 0.0, 1.3);
		// the lean grows with height (the foot stays put); the clump sinks a little as it tips over
		woff.xz += l.xz / max(l.y, 0.001) * amt * push * root;
		VERTEX.y *= 1.0 - 0.22 * amt;
		// leaves shiver while held aside
		woff.xz += vec2(sin(TIME * 13.0 + cw.x * 7.0), cos(TIME * 11.0 + cw.z * 6.0)) * 0.008 * amt * root;
	} else if (push > 0.0) {
		vec3 wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
		woff += part(hw_push0, wp, VERTEX.y) + part(hw_push1, wp, VERTEX.y) + part(hw_push2, wp, VERTEX.y) + part(hw_push3, wp, VERTEX.y);
	}
	VERTEX += transpose(MODEL_NORMAL_MATRIX) * woff;
}

void fragment() {
	// a thin plant's blades are lit alike from both sides, by the normals they were made with (the engine turns a back's round,
	// which leaves half of every tuft of grass in the dark)
	if (!FRONT_FACING && push > 0.0 && !push_clumps) NORMAL = -NORMAL;
	vec3 c = albedo.rgb * COLOR.rgb;
	float share = sky_share(normalize(world_normal).y);
	float f = 1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0);
	// the sun comes through leaves from behind them: a leaf between the eye and the light glows a little
	ALBEDO = c;
	ROUGHNESS = 1.0;
	SPECULAR = 0.0;
	AO = sky_light(share);
	EMISSION = edge_light(c, share, f, rim) + c * night_emission * hw_night;
}

void light() {
	float ndl = dot(NORMAL, LIGHT);
	vec3 lit = sun_light(ndl, wrap, softness, 0.3);
	float through = pow(max(dot(-LIGHT, VIEW), 0.0), 4.0) * (1.0 - clamp(ndl, 0.0, 1.0)) * 0.55;
	DIFFUSE_LIGHT += LIGHT_COLOR / PI * ATTENUATION * (LIGHT_IS_DIRECTIONAL ? sunny : 1.0) * (lit + through * vec3(1.1, 1.0, 0.5));
}
