// The clouds' layer and the panorama it is painted into, shared by the painter (cloud_dome.gdshader) and the sky that shows it
// (sky.gdshader). Metres; the world's middle, on the ground, is the eye (nobody gets near enough to the clouds to tell).
// The layer curves down to the horizon over a small storybook planet, so far clouds sink into the haze and are not cut off.

const float CLOUD_PLANET = 60000.0;
const float CLOUD_BASE = 1000.0;		// where the flat undersides lie ...
const float CLOUD_DEEP = 1250.0;	// ... and how high above them the tallest heap can reach

// How far along the ray d (from the ground) the sphere h metres up is.
float cloud_shell(float dy, float h) {
	float b = CLOUD_PLANET * dy;
	return sqrt(b * b + h * (2.0 * CLOUD_PLANET + h)) - b;
}

// How high over the ground the point t metres along the ray is.
float cloud_height(float dy, float t) { return t * dy + t * t * (1.0 - dy * dy) / (2.0 * CLOUD_PLANET); }

// The panorama: across it once round the horizon, up it from a little under the horizon to straight overhead, finer near
// the horizon, where the clouds are small and one looks most.
const float PANO_LOW = -0.035;		// radians
const float PANO_BEND = 0.8;

vec2 pano_uv(vec3 d) {
	float e = (asin(clamp(d.y, -1.0, 1.0)) - PANO_LOW) / (PI * 0.5 - PANO_LOW);
	return vec2(atan(d.x, d.z) / TAU + 0.5, clamp(e * (1.0 + PANO_BEND) / (e + PANO_BEND), 0.0, 1.0));
}

vec3 pano_dir(vec2 uv) {
	float e = uv.y * PANO_BEND / (1.0 + PANO_BEND - uv.y);
	float el = PANO_LOW + e * (PI * 0.5 - PANO_LOW), az = (uv.x - 0.5) * TAU;
	return vec3(sin(az) * cos(el), sin(el), cos(az) * cos(el));
}

// Where one looked at in the panorama's time, when its clouds stood `moved` metres farther back, what is in d now.
vec3 pano_then(vec3 d, vec2 moved) {
	vec3 p = d * cloud_shell(max(d.y, 0.0), CLOUD_BASE + 350.0);
	p.xz -= moved;
	return normalize(p);
}
