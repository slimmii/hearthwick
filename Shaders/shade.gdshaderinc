// The light every model shares (toon, foliage, sealife, terrain), so a tree, a cow and a carriage stand in the same day:
//   - the sky's light comes from above and the ground throws some of the sun back up: the ambient light is less on what
//     faces down (sky_share, written to AO), which gets a breath of the ground's colour instead (hw_bounce)
//   - the sun's light ends in a soft band that is a little warmer than either side of it (sun_light)
//   - edges against the sky catch some of its colour (edge_light), and what shines mirrors a simple sky (mirror_sky)
// All of it is arithmetic: no texture is read and nothing of the screen. hw_sky and hw_bounce are linear colours that
// World/DayNight.cs sets with the hour, the weather, the snow on the ground, a cave and the depth of the water.
global uniform vec4 hw_sky;     // rgb: the sky low over the horizon, as what shines mirrors it
global uniform vec4 hw_bounce;  // rgb: what the ground throws back up

vec3 srgb_to_linear(vec3 c) {
	return mix(c / 12.92, pow((c + vec3(0.055)) / 1.055, vec3(2.4)), step(vec3(0.04045), c));
}

// How much of the sky a surface facing n (its y in the world) sees, 1 looking up.
float sky_share(float ny) { return ny * 0.5 + 0.5; }
// The ambient light's share of it: nothing is ever quite dark.
float sky_light(float share) { return mix(0.5, 1.0, share); }

// The ground's light on a surface of colour c, and the sky along its edges (f: 1 - how squarely it faces the eye).
vec3 edge_light(vec3 c, float share, float f, float rim) {
	return c * hw_bounce.rgb * (1.0 - share) * (1.0 - share) + mix(c, hw_sky.rgb, 0.3) * f * f * f * rim * (0.35 + 0.65 * share);
}

// The sky as something that shines sees it, along r (a direction in the world): the ground, a bright horizon, the sky above.
vec3 mirror_sky(vec3 r) {
	vec3 up = hw_sky.rgb * mix(vec3(1.0), vec3(0.5, 0.68, 0.92), smoothstep(0.05, 0.8, r.y));
	return mix(hw_bounce.rgb * 0.9, up, smoothstep(-0.12, 0.1, r.y));
}

// The sun (or a lamp) on a surface: a wide, soft band of light; warm: how much warmer the band's own edge is.
vec3 sun_light(float ndl, float wrap, float softness, float warm) {
	float lit = smoothstep(-wrap, -wrap + softness, ndl);
	return lit * mix(vec3(1.0), vec3(1.3, 0.96, 0.82), 4.0 * lit * (1.0 - lit) * warm);
}
