// The 3D cumulus puffs (Clouds.cs): unshaded, softly lit from the sun's side, bright tops and cool shaded bases, rims
// that glow toward the light (silver linings at sunset), and haze toward the sky's own colour with distance so far
// clouds melt into the horizon. Model space: the cloud's base at y = 0, its top at y = 1.
shader_type spatial;
render_mode unshaded, fog_disabled, cull_back, specular_disabled, shadows_disabled;

#include "res://Shaders/sky_common.gdshaderinc"

uniform vec3 lit_color : source_color = vec3(1.0);
uniform vec3 shade_color : source_color = vec3(0.72, 0.78, 0.9);
uniform vec3 rim_color : source_color = vec3(1.0, 0.95, 0.85);
uniform vec3 sky_top : source_color = vec3(0.3, 0.56, 0.9);
uniform vec3 sky_horizon : source_color = vec3(0.8, 0.9, 0.98);
uniform vec3 sky_ground : source_color = vec3(0.55, 0.65, 0.7);
uniform vec3 glow_color : source_color = vec3(1.0, 0.95, 0.85);
uniform float glow_amount = 0.3;
uniform vec3 sun_dir = vec3(0.0, 1.0, 0.0);
uniform vec3 light_dir = vec3(0.0, 1.0, 0.0);
uniform float haze_near = 300.0;
uniform float haze_far = 1350.0;
// the storm at the world's end (the fog the camera stands in there): its density and colour
uniform float mist_density = 0.0;
uniform vec3 mist_color : source_color = vec3(0.9, 0.93, 0.97);

varying vec3 wpos;
varying vec3 wnrm;
varying float hfrac;

void vertex() {
	wpos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	wnrm = MODEL_NORMAL_MATRIX * NORMAL;
	hfrac = clamp(VERTEX.y, 0.0, 1.0);
}

void fragment() {
	vec3 n = normalize(wnrm);
	vec3 tocam = CAMERA_POSITION_WORLD - wpos;
	float dist = length(tocam);
	vec3 v = tocam / dist;
	vec3 l = normalize(light_dir);
	float wrap = dot(n, l) * 0.5 + 0.5;
	// soft two-tone: lit where the surface faces the light and toward the top, shaded at the base
	float light = smoothstep(0.12, 0.8, wrap * 0.6 + hfrac * 0.5 + n.y * 0.15);
	vec3 col = mix(shade_color, lit_color, light);
	float fres = 1.0 - clamp(dot(n, v), 0.0, 1.0);
	float toward = pow(clamp(dot(-v, l), 0.0, 1.0), 4.0);
	// silver lining: the rims glow when the light is behind the cloud
	col += rim_color * pow(fres, 3.0) * (0.04 + 1.1 * toward) * hfrac;
	// haze with distance, toward the sky behind
	vec3 sky = hw_sky_base(-v, sky_top, sky_horizon, sky_ground, glow_color, glow_amount, normalize(sun_dir));
	col = mix(col, sky, smoothstep(haze_near, haze_far, dist) * 0.82);
	// (this shader takes no fog of its own, so the storm's mist is put on here: as thick as the world's)
	col = mix(col, mist_color, 1.0 - exp(-dist * mist_density));
	ALBEDO = col;
}
