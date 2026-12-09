// The 3D cumulus (Clouds.cs, meshes from Clouds.Mesh.cs): unshaded, softly lit from the sun's side as one volume (the
// heap's normal from COLOR.rgb, the puff's own only adds its lumps), bright tops and cool shaded bases, creases between
// the puffs (COLOR.a) and the flat underside a little deeper in shade, light coming through the thin rims on the shaded
// side, rims that glow toward the light (silver linings at sunset), soft ragged edges that fade into the sky, and haze
// toward the sky's own colour with distance so far clouds melt into the horizon. Model space: the cloud's base at
// y = 0, its top at y = 1. It is drawn blended over a depth prepass: only the cloud's nearest surface shows, and its
// soft rims show what is behind them.
shader_type spatial;
render_mode unshaded, fog_disabled, cull_back, specular_disabled, shadows_disabled, depth_prepass_alpha, blend_mix;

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
// how much of the cloud there is (it thins out toward the far plane)
instance uniform float fade = 1.0;
// the wall round the world's end (Clouds.Wall.cs) is merged into a few meshes: each vertex stays in its bank's model
// space with the bank's number plus one in UV.x (0: a cloud of its own), and the bank's transform is column UV.x - 1 of
// this texture (rows 0-2: the transform's rows; 3-5: its normal matrix' rows)
uniform sampler2D wall_xf : filter_nearest, repeat_disable;

varying vec3 wpos;
varying vec3 wnrm;
varying vec3 heapn;
varying vec3 opos;
varying float hfrac;
varying float crease;

// value noise in model space (small coordinates: a cheap fract hash is enough)
float hash3(vec3 p) {
	p = fract(p * vec3(0.1031, 0.1030, 0.0973));
	p += dot(p, p.yxz + 33.33);
	return fract((p.x + p.y) * p.z);
}
float noise3(vec3 x) {
	vec3 i = floor(x), f = x - i;
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(mix(hash3(i), hash3(i + vec3(1, 0, 0)), f.x), mix(hash3(i + vec3(0, 1, 0)), hash3(i + vec3(1, 1, 0)), f.x), f.y),
		mix(mix(hash3(i + vec3(0, 0, 1)), hash3(i + vec3(1, 0, 1)), f.x), mix(hash3(i + vec3(0, 1, 1)), hash3(i + vec3(1, 1, 1)), f.x), f.y), f.z);
}

void vertex() {
	opos = VERTEX;
	hfrac = clamp(VERTEX.y, 0.0, 1.0);
	crease = COLOR.a;
	mat3 bank_nrm = mat3(1.0);
	if (UV.x > 0.5) {
		// a bank of the wall: stood where it is here (its instance is the world's origin)
		int b = int(UV.x + 0.5) - 1;
		vec4 r0 = texelFetch(wall_xf, ivec2(b, 0), 0), r1 = texelFetch(wall_xf, ivec2(b, 1), 0), r2 = texelFetch(wall_xf, ivec2(b, 2), 0);
		VERTEX = vec3(dot(r0.xyz, VERTEX) + r0.w, dot(r1.xyz, VERTEX) + r1.w, dot(r2.xyz, VERTEX) + r2.w);
		bank_nrm = transpose(mat3(texelFetch(wall_xf, ivec2(b, 3), 0).xyz, texelFetch(wall_xf, ivec2(b, 4), 0).xyz, texelFetch(wall_xf, ivec2(b, 5), 0).xyz));
		NORMAL = bank_nrm * NORMAL;
	}
	wpos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	wnrm = MODEL_NORMAL_MATRIX * NORMAL;
	heapn = MODEL_NORMAL_MATRIX * (bank_nrm * (COLOR.rgb * 2.0 - 1.0));
}

void fragment() {
	vec3 nb = normalize(wnrm);
	// lit as one volume: mostly the heap's normal, the puff's own for its lumps
	vec3 n = normalize(mix(nb, normalize(heapn), 0.6));
	vec3 tocam = CAMERA_POSITION_WORLD - wpos;
	float dist = length(tocam);
	vec3 v = tocam / dist;
	vec3 l = normalize(light_dir);
	// a fine billowing over the puffs: tilts the light a little and frays the edges
	float bill = noise3(opos * 9.0) * 0.65 + noise3(opos * 21.0) * 0.35 - 0.5;
	float wrap = dot(n, l) * 0.5 + 0.5;
	// soft two-tone: lit where the surface faces the light and toward the top, shaded at the base
	float light = smoothstep(0.12, 0.8, wrap * 0.6 + hfrac * 0.5 + n.y * 0.15 + bill * 0.1 - crease * 0.12);
	vec3 col = mix(shade_color, lit_color, light);
	// creases between the puffs and the flat underside sink a little deeper into the shade
	vec3 deep = shade_color * vec3(0.86, 0.88, 0.93);
	col = mix(col, deep, crease * 0.45 * (1.0 - 0.6 * light));
	float under = smoothstep(0.35, 0.95, -nb.y);
	col = mix(col, deep, under * 0.35);
	float facing = clamp(dot(nb, v), 0.0, 1.0);
	float fres = 1.0 - facing;
	// light through the thin rims on the shaded side (the cloud is thinnest where it curves away)
	col = mix(col, mix(lit_color, shade_color, 0.35), pow(fres, 2.0) * (1.0 - light) * 0.45 * (1.0 - under) * (1.0 - crease));
	float toward = pow(clamp(dot(-v, l), 0.0, 1.0), 4.0);
	// silver lining: the rims glow when the light is behind the cloud
	col += rim_color * pow(fres, 3.0) * (0.04 + 1.1 * toward) * hfrac * (1.0 - crease);
	// haze with distance, toward the sky behind
	vec3 sky = hw_sky_base(-v, sky_top, sky_horizon, sky_ground, glow_color, glow_amount, normalize(sun_dir));
	float haze = smoothstep(haze_near, haze_far, dist);
	col = mix(col, sky, haze * 0.82);
	// (this shader takes no fog of its own, so the storm's mist is put on here: as thick as the world's)
	col = mix(col, mist_color, 1.0 - exp(-dist * mist_density));
	ALBEDO = col;
	// soft, frayed edges where the heap curves away, the far ones a little softer still: its outline against the sky.
	// The puffs' own outlines inside it stay whole, so nothing of the inside shows through them, and so does the flat
	// underside seen aslant from the ground.
	vec3 nm = normalize(mix(nb, normalize(heapn), 0.8));
	float outline = clamp(dot(nm, v), 0.0, 1.0) + max(-nm.y, 0.0) * 0.6;
	ALPHA = smoothstep(0.0, 0.3 + 0.1 * haze, outline + bill * 0.16 - 0.03) * fade;
}
