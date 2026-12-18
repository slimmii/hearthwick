// A rune stone's light (Runestones/RuneMeshes.cs: Light, Runestones/RuneStonesFeature.cs): strips over the rune's grooves
// whose UV.x is how far along the whole rune that point is, in the order the strokes were cut, and UV.y across. `lit` is
// how far the light has run along it (0 to 1), with a bright head where it is running; `glow` how bright what is lit
// shines; `sweep` a faint shimmer that runs along the strokes (a rune that waits to be woken, at night), negative for
// none, and `shine` how bright it is. Added onto what is behind, unshaded, bright enough to catch the glow.
shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_back, shadows_disabled, fog_disabled;

uniform vec4 color : source_color = vec4(1.0, 0.85, 0.54, 1.0);
instance uniform float lit = 0.0;
instance uniform float glow = 0.0;
instance uniform float sweep = -1.0;
instance uniform float shine = 0.5;

void fragment() {
	float t = UV.x;
	// (soft across the stroke: full in the middle, nothing at its edges)
	float across = abs(UV.y - 0.5) * 2.0;
	float core = 1.0 - smoothstep(0.25, 1.0, across);
	float on = 1.0 - smoothstep(lit - 0.003, lit + 0.003, t);
	// the head: where the light is running now, whiter
	float head = lit > 0.0 && lit < 1.0 ? exp(-pow((lit - t) / 0.03, 2.0)) * step(t, lit + 0.006) : 0.0;
	float shimmer = sweep >= 0.0 ? exp(-pow((t - sweep) / 0.07, 2.0)) : 0.0;
	float a = core * (glow * on + head * 2.2 + shimmer * shine);
	ALBEDO = mix(color.rgb, vec3(1.0, 0.97, 0.9), clamp(head, 0.0, 1.0) * 0.6) * a;
}
